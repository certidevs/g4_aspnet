using System.Security.Claims;
using G4AspNet.Models;

namespace G4AspNet.Utilities;

/// <summary>Atajos legibles para obtener datos de la cuenta autenticada.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Obtiene el ID que Identity guardó en la cookie. Las acciones que lo usan ya
    /// tienen <c>[Authorize]</c>; si faltase la claim sería un error de configuración.
    /// </summary>
    public static string GetRequiredUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("La sesión autenticada no contiene el identificador del usuario.");

    /// <summary>
    /// Comprueba que el usuario tiene permisos para acceder a los tickets que son suyos.
    /// Así se evita que un usuario pueda poner en la ruta Tickets/Details/{nº ticket}
    /// Si es admin o Team Leader puede acceder a todos los tickets
    /// </summary>
    public static bool CanAccess(this ClaimsPrincipal user, Ticket ticket)
    {
        if(ticket.AdminOnly) return user.IsInRole(RoleNames.Admin);
        if(user.IsInRole(RoleNames.Admin) || user.IsInRole(RoleNames.TeamLeader)) return true;
        var userId = user.GetRequiredUserId();
        if(user.IsInRole(RoleNames.Technician)) return ticket.AssignedToId == userId;

        return ticket.CreatedById == userId;
    }
}
