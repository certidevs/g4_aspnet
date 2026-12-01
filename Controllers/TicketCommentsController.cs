
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using G4AspNet.Data;
using G4AspNet.Models;
using G4AspNet.Utilities;

namespace G4AspNet.Controllers;

// Admin, User, Technician y TeamLeader pueden consultar comentarios.
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician + "," + RoleNames.TeamLeader)]
public class TicketCommentsController : Controller
{
    private readonly ApplicationDbContext context;

    public TicketCommentsController(ApplicationDbContext context)
    {
        this.context = context;
    }

    // GET: /TicketComments
    // Lista los comentarios que puede consultar el usuario.
    public async Task<IActionResult> Index(
        string tipo = "todos",
        string? creadorId = null,
        int? proyectoId = null)
    {
        var consulta = context.TicketComments.AsQueryable();

        // Restringimos los comentarios según el rol.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (User.IsInRole(RoleNames.Technician))
        {
            consulta = consulta.Where(c => c.Ticket.AssignedToId == userId);
        }
        else if (User.IsInRole(RoleNames.User))
        {
            consulta = consulta.Where(c => c.Ticket.CreatedById == userId);
        }

        // Los usuarios normales no pueden consultar comentarios internos.
        if (!PuedeVerComentariosInternos())
        {
            consulta = consulta.Where(c => !c.IsInternal);
        }

        // Los filtros adicionales están disponibles para el administrador.
        if (User.IsInRole(RoleNames.Admin))
        {
            var creadores = await consulta
                .Select(c => new
                {
                    Id = c.Ticket.CreatedById,
                    Nombre = c.Ticket.CreatedBy.DisplayName
                        ?? c.Ticket.CreatedBy.UserName
                })
                .Distinct()
                .OrderBy(c => c.Nombre)
                .ToDictionaryAsync(c => c.Id, c => c.Nombre);

            var proyectos = await consulta
                .Select(c => new
                {
                    Id = c.Ticket.ProjectId,
                    Nombre = c.Ticket.Project.Name
                })
                .Distinct()
                .OrderBy(p => p.Nombre)
                .ToDictionaryAsync(p => p.Id, p => p.Nombre);

            if (tipo == "internos")
            {
                consulta = consulta.Where(c => c.IsInternal);
            }
            else if (tipo == "publicos")
            {
                consulta = consulta.Where(c => !c.IsInternal);
            }
            else
            {
                tipo = "todos";
            }

            if (!string.IsNullOrWhiteSpace(creadorId))
            {
                consulta = consulta.Where(
                    c => c.Ticket.CreatedById == creadorId);
            }

            if (proyectoId.HasValue)
            {
                consulta = consulta.Where(
                    c => c.Ticket.ProjectId == proyectoId.Value);
            }

            ViewBag.Tipo = tipo;
            ViewBag.Creadores = creadores;
            ViewBag.CreadorId = creadorId;
            ViewBag.Proyectos = proyectos;
            ViewBag.ProyectoId = proyectoId;
        }

        // Cargamos el ticket y el autor de cada comentario.
        // Conservamos el historial completo.
        var comments = await consulta
            .Include(c => c.Ticket)
            .Include(c => c.Author)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

        return View(comments);
    }

    // GET: /TicketComments/Details/1
    // Muestra el detalle si el usuario tiene acceso al ticket.
    public async Task<IActionResult> Details(int id)
    {
        var comment = await context.TicketComments
            .Include(c => c.Ticket)
            .Include(c => c.Author)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comment == null)
        {
            return NotFound();
        }

        // Comprobamos el acceso al ticket relacionado.
        if (!User.CanAccess(comment.Ticket))
        {
            return Forbid();
        }

        // Ocultamos los comentarios internos a quien no tenga permisos.
        if (comment.IsInternal && !PuedeVerComentariosInternos())
        {
            return Forbid();
        }

        return View(comment);
    }

    // GET: /TicketComments/Create?ticketId=1
    // Muestra el formulario para crear un comentario.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician)]
    public async Task<IActionResult> Create(int? ticketId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        await CargarTicketsAsync(userId, ticketId);

        if (ticketId.HasValue &&
            !((IEnumerable<SelectListItem>)ViewBag.Tickets)
                .Any(t => t.Value == ticketId.Value.ToString()))
        {
            return Forbid();
        }

        return View("Form", new TicketComment
        {
            TicketId = ticketId ?? 0
        });
    }

    // GET: /TicketComments/Edit/1
    // Solo el autor o un administrador pueden editar.
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician)]
    public async Task<IActionResult> Edit(int id)
    {
        var comment = await context.TicketComments
            .Include(c => c.Ticket)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comment == null)
        {
            return NotFound();
        }

        if (!User.CanAccess(comment.Ticket) || !CanManageComment(comment))
        {
            return Forbid();
        }

        // El comentario conserva su ticket original.
        await CargarTicketsAsync(
            comment.Ticket.CreatedById,
            comment.TicketId);

        return View("Form", comment);
    }

    // POST: /TicketComments/Save
    // Crea o actualiza un comentario.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician)]
    public async Task<IActionResult> Save(TicketComment comment)
    {
        // El formulario no envía las relaciones completas.
        ModelState.Remove(nameof(TicketComment.Ticket));
        ModelState.Remove(nameof(TicketComment.Author));
        ModelState.Remove(nameof(TicketComment.AuthorId));

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (comment.Id == 0 && userId == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Tienes que iniciar sesión para escribir un comentario.");
        }

        // Los comentarios internos solo pueden crearlos técnicos y administradores.
        if (comment.IsInternal &&
            !User.IsInRole(RoleNames.Technician) &&
            !User.IsInRole(RoleNames.Admin))
        {
            ModelState.AddModelError(
                nameof(TicketComment.IsInternal),
                "No tienes permiso para crear comentarios internos.");
        }

        if (!ModelState.IsValid)
        {
            if (comment.Id == 0)
            {
                await CargarTicketsAsync(userId, comment.TicketId);
            }

            return View("Form", comment);
        }

        var isNew = comment.Id == 0;

        if (isNew)
        {
            // Buscamos el ticket al que pertenece el comentario.
            var ticket = await context.Tickets
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == comment.TicketId);

            if (ticket == null)
            {
                return NotFound();
            }

            if (!User.CanAccess(ticket))
            {
                return Forbid();
            }

            // Asignamos el autor desde la sesión autenticada.
            comment.AuthorId = userId!;
            comment.CreatedAt = DateTime.UtcNow;

            context.TicketComments.Add(comment);
        }
        else
        {
            var existing = await context.TicketComments
                .Include(c => c.Ticket)
                .FirstOrDefaultAsync(c => c.Id == comment.Id);

            if (existing == null)
            {
                return NotFound();
            }

            if (!User.CanAccess(existing.Ticket) ||
                !CanManageComment(existing))
            {
                return Forbid();
            }

            existing.Message = comment.Message;
            existing.IsInternal = comment.IsInternal;

            // Conservamos el ticket y el autor originales.
            comment.TicketId = existing.TicketId;
        }

        await context.SaveChangesAsync();

        TempData["Message"] = isNew
            ? "Comentario añadido correctamente."
            : "Comentario actualizado correctamente.";

        return RedirectToAction(
            "Details",
            "Tickets",
            new { id = comment.TicketId });
    }

    // POST: /TicketComments/Delete/1
    // Solo el autor o un administrador pueden eliminar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician)]
    public async Task<IActionResult> Delete(int id)
    {
        var comment = await context.TicketComments
            .Include(c => c.Ticket)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comment == null)
        {
            return NotFound();
        }

        if (!User.CanAccess(comment.Ticket) ||
            !CanManageComment(comment))
        {
            return Forbid();
        }

        context.TicketComments.Remove(comment);

        await context.SaveChangesAsync();

        TempData["Message"] = "Comentario eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    // Carga los tickets que el usuario puede seleccionar.
    private async Task CargarTicketsAsync(
        string? userId,
        int? ticketSeleccionado = null)
    {
        var ticketsQuery = context.Tickets
            .AsNoTracking()
            .AsQueryable();

        if (User.IsInRole(RoleNames.Technician))
        {
            ticketsQuery = ticketsQuery
                .Where(t => t.AssignedToId == userId);
        }
        else if (User.IsInRole(RoleNames.User))
        {
            ticketsQuery = ticketsQuery
                .Where(t => t.CreatedById == userId);
        }

        var tickets = await ticketsQuery
            .OrderByDescending(t => t.Id)
            .Select(t => new
            {
                t.Id,
                Nombre = "#" + t.Id + " - " + t.Title
            })
            .ToListAsync();

        ViewBag.Tickets = new SelectList(
            tickets,
            nameof(Ticket.Id),
            "Nombre",
            ticketSeleccionado);
    }

    // Comprueba quién puede consultar comentarios internos.
    private bool PuedeVerComentariosInternos()
    {
        return User.IsInRole(RoleNames.Technician)
            || User.IsInRole(RoleNames.TeamLeader)
            || User.IsInRole(RoleNames.Admin);
    }

    // Comprueba si el usuario es el autor o un administrador.
    private bool CanManageComment(TicketComment comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return User.IsInRole(RoleNames.Admin)
            || userId == comment.AuthorId;
    }
}
