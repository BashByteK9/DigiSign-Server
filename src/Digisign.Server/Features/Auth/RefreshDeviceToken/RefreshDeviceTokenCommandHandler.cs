using Digisign.Server.Common;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Features.Auth.DeviceToken;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Auth.RefreshDeviceToken;

public sealed class RefreshDeviceTokenCommandHandler : IRequestHandler<RefreshDeviceTokenCommand, Result<DeviceTokenResult>>
{
    private readonly AppDbContext _db;
    private readonly JwtTokenGenerator _tokenGenerator;

    public RefreshDeviceTokenCommandHandler(AppDbContext db, JwtTokenGenerator tokenGenerator)
    {
        _db = db;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<Result<DeviceTokenResult>> Handle(RefreshDeviceTokenCommand request, CancellationToken cancellationToken)
    {
        var incomingHash = JwtTokenGenerator.HashToken(request.RefreshToken);
        var existing = await _db.DeviceRefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == incomingHash, cancellationToken);

        if (existing is null)
        {
            return Result<DeviceTokenResult>.Failure(ErrorCodes.InvalidToken, "Refresh token not recognized.");
        }

        if (existing.RevokedAt is not null)
        {
            // Reuse of an already-rotated token is a compromise signal - revoke every other
            // still-active refresh token for this device/license as a defensive measure.
            var siblingTokens = await _db.DeviceRefreshTokens
                .Where(t => t.DeviceId == existing.DeviceId && t.LicenseId == existing.LicenseId && t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var sibling in siblingTokens)
            {
                sibling.RevokedAt = DateTimeOffset.UtcNow;
            }

            if (siblingTokens.Count > 0)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            return Result<DeviceTokenResult>.Failure(ErrorCodes.InvalidToken, "Refresh token has already been used.");
        }

        if (existing.ExpiresAt < DateTimeOffset.UtcNow)
        {
            return Result<DeviceTokenResult>.Failure(ErrorCodes.InvalidToken, "Refresh token has expired.");
        }

        var now = DateTimeOffset.UtcNow;
        var (accessToken, accessExpiresAt) = _tokenGenerator.GenerateDeviceAccessToken(existing.LicenseId, existing.DeviceId,
            (await _db.Licenses.Where(l => l.Id == existing.LicenseId).Select(l => l.CustomerId).FirstAsync(cancellationToken)));

        var newRefreshToken = JwtTokenGenerator.GenerateOpaqueToken();
        var newRefreshHash = JwtTokenGenerator.HashToken(newRefreshToken);
        var newRefreshExpiresAt = now.Add(_tokenGenerator.RefreshTokenLifetime);

        existing.RevokedAt = now;
        existing.ReplacedByTokenHash = newRefreshHash;

        _db.DeviceRefreshTokens.Add(new DeviceRefreshToken
        {
            Id = Guid.NewGuid(),
            LicenseId = existing.LicenseId,
            DeviceId = existing.DeviceId,
            TokenHash = newRefreshHash,
            ExpiresAt = newRefreshExpiresAt,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<DeviceTokenResult>.Success(new DeviceTokenResult(accessToken, accessExpiresAt, newRefreshToken, newRefreshExpiresAt));
    }
}
