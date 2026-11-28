using System.Security.Claims;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Digisign.Server.Features.Auth.PortalLogin;

public sealed class PortalLoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (
            [FromForm] string email,
            [FromForm] string password,
            [FromForm] string? returnUrl,
            HttpContext httpContext,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            var result = await mediator.Send(new PortalLoginCommand(email, password), cancellationToken);
            if (!result.IsSuccess)
            {
                return Results.Redirect("/login?error=1");
            }

            var user = result.Value!;
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.ToString())
            };
            if (user.CustomerId is { } customerId)
            {
                claims.Add(new Claim("customer_id", customerId.ToString()));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            var defaultHome = user.Role == UserRole.Admin ? "/admin/customers" : "/dashboard";
            return Results.Redirect(string.IsNullOrWhiteSpace(returnUrl) ? defaultHome : returnUrl);
        });
    }
}
