using G4AspNet.Data;
using G4AspNet.Models;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace G4AspNet.Controllers;

/// <summary>Página de inicio del centro de ayuda con un resumen de tickets por rol.</summary>
public sealed class HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User);
        var isAdmin = User.IsInRole(RoleNames.Admin);
        var isTeamLeader = User.IsInRole(RoleNames.TeamLeader);
        var isTechnician = User.IsInRole(RoleNames.Technician);

        var tickets = context.Tickets.AsQueryable();
        if (isTechnician)
        {
            tickets = tickets.Where(t => t.AssignedToId == userId);
        }
        else if (!isAdmin && !isTeamLeader)
        {
            tickets = tickets.Where(t => t.CreatedById == userId);
        }

        var ticketCounts = await tickets
            .GroupBy(t => t.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count);
        ViewData["OpenTickets"] = ticketCounts.GetValueOrDefault(TicketStatus.Open);
        ViewData["InProgressTickets"] = ticketCounts.GetValueOrDefault(TicketStatus.InProgress)
            + ticketCounts.GetValueOrDefault(TicketStatus.WaitingCustomer);
        ViewData["ResolvedTickets"] = ticketCounts.GetValueOrDefault(TicketStatus.Resolved)
            + ticketCounts.GetValueOrDefault(TicketStatus.Closed);

        if (isAdmin)
        {
            ViewData["Companies"] = await context.Companies.CountAsync();
        }

        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
    });
}