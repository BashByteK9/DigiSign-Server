using System.Security.Claims;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Common.Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Digisign.Server.Features.Auth.RegisterCustomer;

public sealed class RegisterCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", async (
            [FromForm] string? companyName,
            [FromForm] string? contactPerson,
            [FromForm] string email,
            [FromForm] string password,
            [FromForm] string? phone,
            HttpContext httpContext,
            IMediator mediator,
            CancellationToken cancellationToken) =>
        {
            var command = new RegisterCustomerCommand(companyName, contactPerson, email, password, phone, ActorUserId: null);
            var result = await mediator.Send(command, cancellationToken);

            if (!result.IsSuccess)
            {
                return Results.Redirect($"/register?error={Uri.EscapeDataString(result.ErrorMessage!)}");
            }

            var user = result.Value!;
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.ToString()),
                new("customer_id", user.CustomerId.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return Results.Redirect("/dashboard");
        });
    }
}
