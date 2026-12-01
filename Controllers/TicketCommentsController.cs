using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims; // lo necesita el bloque comentado de abajo (ClaimTypes)
using G4AspNet.Data;
using G4AspNet.Models; // lo necesita el bloque comentado de abajo (TicketComment)
using G4AspNet.Utilities;
namespace G4AspNet.Controllers;


// CÓDIGOS DE LOS PERMISOS DE ACCESO

[Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician + "," + RoleNames.TeamLeader)]
public class TicketCommentsController : Controller
{
    private readonly ApplicationDbContext context;

    public TicketCommentsController(ApplicationDbContext context)
    {
        this.context = context;
    }

    // GET: /TicketComments
    public IActionResult Index(string tipo = "todos", string? creadorId = null, int? proyectoId = null)
    {
        var consulta = context.TicketComments.AsQueryable();

        if (!PuedeVerComentariosInternos())
        {
            consulta = consulta.Where(c => !c.IsInternal);
        }
        
        if (!User.IsInRole(RoleNames.Admin))
        {
            consulta = consulta.Where(c => !c.Ticket.AdminOnly);
        }

        if (!User.IsInRole(RoleNames.Admin) && !User.IsInRole(RoleNames.TeamLeader))
        {
            var userId = User.GetRequiredUserId();

            consulta = User.IsInRole(RoleNames.Technician)
                ? consulta.Where(c => c.Ticket.AssignedToId == userId)
                : consulta.Where(c => c.Ticket.CreatedById == userId);
        }

        if (User.IsInRole(RoleNames.Admin))
        {
            var creadores = consulta
                .Select(c => new
                {
                    Id = c.Ticket.CreatedById,
                    Nombre = c.Ticket.CreatedBy.DisplayName ?? c.Ticket.CreatedBy.UserName
                })
                .Distinct()
                .OrderBy(c => c.Nombre)
                .ToDictionary(c => c.Id, c => c.Nombre);

            var proyectos = consulta
                .Select(c => new
                {
                    Id = c.Ticket.ProjectId,
                    Nombre = c.Ticket.Project.Name
                })
                .Distinct()
                .OrderBy(p => p.Nombre)
                .ToDictionary(p => p.Id, p => p.Nombre);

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
                consulta = consulta.Where(c => c.Ticket.CreatedById == creadorId);
            }

            if (proyectoId.HasValue)
            {
                consulta = consulta.Where(c => c.Ticket.ProjectId == proyectoId.Value);
            }

            ViewBag.Tipo = tipo;
            ViewBag.Creadores = creadores;
            ViewBag.CreadorId = creadorId;
            ViewBag.Proyectos = proyectos;
            ViewBag.ProyectoId = proyectoId;
        }

        var ultimosComentarios = consulta
            .GroupBy(c => c.TicketId)
            .Select(grupo => grupo
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .Select(c => c.Id)
                .First());

        var comments = context.TicketComments
            .Where(c => ultimosComentarios.Contains(c.Id))
            .Include(c => c.Ticket)
            .Include(c => c.Author)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToList();

        return View(comments);
    }

    // GET: /TicketComments/Details/1
    public IActionResult Details(int id)
    {
        // Comprobamos si el usuario puede consultar comentarios internos.
        // Preparamos la consulta cargando el ticket y el autor.
        var consulta = context.TicketComments
            .Include(c => c.Ticket)
            .Include(c => c.Author)
            .AsQueryable();

        // Si no tiene permisos, excluimos los comentarios internos.
        if (!PuedeVerComentariosInternos())
        {
            consulta = consulta.Where(c => !c.IsInternal);
        }

        // Buscamos el comentario solicitado.
        var comment = consulta.FirstOrDefault(c => c.Id == id);

        if (comment == null)
        {
            return NotFound();
        }

        return View(comment);
    }

    // DESCOMENTA DESDE AQUÍ (issue #18): Create, Edit, Save y Delete
    // Pasos: 1) quita este comentario (borra la primera línea y la última, FIN DESCOMENTA), 2) ajusta los campos de tu entidad, 3) descomenta y ajusta Views/TicketComments/Form.cshtml, 4) descomenta los botones de Index y Details (y el botón "Añadir comentario" de Views/Tickets/Details.cshtml).
    // Modelo a copiar: CompaniesController (ejemplo completo y probado).
    // Los comentarios se crean desde el detalle de un ticket: el botón lleva a Create con el ticketId.

    // GET: /TicketComments/Create?ticketId=1
    // Muestra el formulario vacío para comentar el ticket indicado. Crear y Editar comparten la vista Form.
    public async Task<IActionResult> Create(int ticketId)
    {
        // Comprobamos que el ticket existe antes de enseñar el formulario
        var ticketExists = await context.Tickets.AnyAsync(t => t.Id == ticketId);
        if (!ticketExists)
        {
            return NotFound();
        }

        var ticket = await context.Tickets.FindAsync(ticketId);

        if (ticket == null)
        {
            return NotFound();
        }

        if (!User.CanAccess(ticket))
        {
            return Forbid();
        }

        return View("Form", new TicketComment { TicketId = ticketId });
    }

    // GET: /TicketComments/Edit/1
    // Muestra el mismo formulario, relleno con los datos del comentario
    /* public async Task<IActionResult> Edit(int id)
    {
        // FindAsync busca por clave primaria y devuelve null si no existe
        var comment = await context.TicketComments.FindAsync(id);
        if (comment == null)
        {
            return NotFound();
        }

        return View("Form", comment);
    } */

    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician)]
    public async Task<IActionResult> Edit(int id)
    {
        // Buscamos el comentario que se quiere editar.
        var comment = await context.TicketComments.FindAsync(id);

        if (comment == null)
        {
            return NotFound();
        }

        // Solo el autor o un administrador pueden editarlo.
        if (!CanManageComment(comment))
        {
            return Forbid();
        }

        return View("Form", comment);
    }

    // POST: /TicketComments/Save
    // Crea o actualiza según el Id: 0 = comentario nuevo, otro valor = comentario que ya existe
    [HttpPost]
    public async Task<IActionResult> Save(TicketComment comment)
    {
        var isNew = comment.Id == 0;
        if (!isNew && !User.IsInRole(RoleNames.Admin) &&
            !User.IsInRole(RoleNames.User) && !User.IsInRole(RoleNames.Technician))
        {
            return Forbid();
        }

        // El formulario solo envía TicketId, Message e IsInternal. Los objetos Ticket y Author y el AuthorId
        // no vienen del formulario; como en el modelo no son nulos, MVC los marcaría como "obligatorios"
        // y el formulario nunca validaría: quitamos esas validaciones.
        ModelState.Remove(nameof(TicketComment.Ticket));
        ModelState.Remove(nameof(TicketComment.Author));
        ModelState.Remove(nameof(TicketComment.AuthorId));

        // Autor del comentario: el usuario que ha iniciado sesión (su Id está en la cookie de sesión)
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (isNew && userId == null)
        {
            ModelState.AddModelError(string.Empty, "Tienes que iniciar sesión para escribir un comentario.");
        }

        // CONTROL DE PERMISOS PARA CREAR COMENTARIOS INTERNOS

        // Los comentarios internos solo pueden crearlos técnicos y administradores.
        if (comment.IsInternal &&
            !User.IsInRole(RoleNames.Technician) &&
            !User.IsInRole(RoleNames.Admin))
        {
            ModelState.AddModelError(
                nameof(TicketComment.IsInternal),
                "No tienes permiso para crear comentarios internos.");
        }

        // Si algo no valida, volvemos al formulario con los errores
        if (!ModelState.IsValid)
        {
            return View("Form", comment);
        }

        if (isNew)
        {
            // CREAR: comprobamos que el ticket existe (el TicketId viaja en un campo oculto)
            var ticket = await context.Tickets.FindAsync(comment.TicketId);
            if (ticket == null)
            {
                return NotFound();
            }

            if (!User.CanAccess(ticket))
            {
                return Forbid();
            }

            // Estos datos no vienen del formulario, los pone el servidor
            comment.AuthorId = userId!; // no es null: arriba hemos comprobado que hay sesión iniciada
            comment.CreatedAt = DateTime.UtcNow;
            context.TicketComments.Add(comment);
        }
        else
        {
            // EDITAR: cargamos el comentario y solo cambiamos el mensaje y si es interno.
            var existing = await context.TicketComments.FindAsync(comment.Id);

            if (existing == null)
            {
                return NotFound();
            }

            // Solo el autor o un administrador pueden guardar cambios.
            if (!CanManageComment(existing))
            {
                return Forbid();
            }

            existing.Message = comment.Message;
            existing.IsInternal = comment.IsInternal;

            // Conservamos el ticket original para volver a sus detalles.
            comment.TicketId = existing.TicketId;
        }

        await context.SaveChangesAsync();

        // TempData guarda un mensaje para la siguiente petición; el _Layout lo muestra
        TempData["Message"] = isNew ? "Comentario añadido correctamente." : "Comentario actualizado correctamente.";

        // Volvemos al detalle del ticket, que es donde se ven los comentarios
        return RedirectToAction("Details", "Tickets", new { id = comment.TicketId });
    }

    // POST: /TicketComments/Delete/1
    // POST: /TicketComments/Delete/1
    [HttpPost]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.User + "," + RoleNames.Technician)]
    public async Task<IActionResult> Delete(int id)
    {
        // Buscamos el comentario que se quiere eliminar.
        var comment = await context.TicketComments.FindAsync(id);

        if (comment == null)
        {
            return NotFound();
        }

        // Solo el autor o un administrador pueden eliminarlo.
        if (!CanManageComment(comment))
        {
            return Forbid();
        }

        context.TicketComments.Remove(comment);

        await context.SaveChangesAsync();

        TempData["Message"] = "Comentario eliminado correctamente.";

        return RedirectToAction(nameof(Index));
    }

    private bool PuedeVerComentariosInternos()
    {
        return User.IsInRole(RoleNames.Technician)
            || User.IsInRole(RoleNames.TeamLeader)
            || User.IsInRole(RoleNames.Admin);
    }

    // Comprueba si el usuario actual es el autor del comentario o un administrador.
    private bool CanManageComment(TicketComment comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return User.IsInRole(RoleNames.Admin) || userId == comment.AuthorId;
    }

}
