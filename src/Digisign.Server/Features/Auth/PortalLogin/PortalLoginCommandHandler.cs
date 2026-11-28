using Digisign.Server.Common;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Auth.PortalLogin;

public sealed class PortalLoginCommandHandler : IRequestHandler<PortalLoginCommand, Result<PortalLoginResult>>
{
    private readonly AppDbContext _db;

    public PortalLoginCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PortalLoginResult>> Handle(PortalLoginCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (user is null || !user.IsActive || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result<PortalLoginResult>.Failure(ErrorCodes.InvalidCredentials, "Invalid email or password.");
        }

        return Result<PortalLoginResult>.Success(new PortalLoginResult(user.Id, user.Email, user.Role, user.CustomerId));
    }
}
