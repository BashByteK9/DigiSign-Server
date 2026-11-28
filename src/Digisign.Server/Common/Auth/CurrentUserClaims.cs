using System.Security.Claims;

namespace Digisign.Server.Common.Auth;

public static class CurrentUserClaims
{
    public static Guid GetUserId(ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? throw new InvalidOperationException("Missing user id claim."));

    public static Guid? GetCustomerId(ClaimsPrincipal user)
    {
        var value = user.FindFirstValue("customer_id");
        return string.IsNullOrEmpty(value) ? null : Guid.Parse(value);
    }

    public static bool IsAdmin(ClaimsPrincipal user) => user.IsInRole("Admin");
}
