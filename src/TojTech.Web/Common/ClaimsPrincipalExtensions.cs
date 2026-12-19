using System.Security.Claims;

namespace TojTech.Web.Common;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Идентификатор вошедшего пользователя из cookie.</summary>
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new InvalidOperationException("Пользователь не авторизован.");

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole("Admin");
}
