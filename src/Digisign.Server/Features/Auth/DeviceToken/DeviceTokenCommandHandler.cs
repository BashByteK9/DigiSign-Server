using Digisign.Server.Common;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Auth.DeviceToken;

public sealed class DeviceTokenCommandHandler : IRequestHandler<DeviceTokenCommand, Result<DeviceTokenResult>>
{
    private readonly AppDbContext _db;
    private readonly JwtTokenGenerator _tokenGenerator;

    public DeviceTokenCommandHandler(AppDbContext db, JwtTokenGenerator tokenGenerator)
    {
        _db = db;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<Result<DeviceTokenResult>> Handle(DeviceTokenCommand request, CancellationToken cancellationToken)
    {
        var license = await _db.Licenses.FirstOrDefaultAsync(l => l.LicenseKeyValue == request.LicenseKeyValue, cancellationToken);
        if (license is null)
        {
            return Result<DeviceTokenResult>.Failure(ErrorCodes.NotFound, "Invalid license key.");
        }

        var device = await _db.Devices.FirstOrDefaultAsync(
            d => d.CustomerId == license.CustomerId && d.DeviceFingerprint == request.DeviceFingerprint,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;
        if (device is null)
        {
            device = new Device
            {
                Id = Guid.NewGuid(),
                CustomerId = license.CustomerId,
                DeviceFingerprint = request.DeviceFingerprint,
                DeviceName = request.DeviceName,
                UserName = request.UserName,
                RegistrationDate = now,
                Status = DeviceStatus.Active,
                Created = now
            };
            _db.Devices.Add(device);
        }

        var (accessToken, accessExpiresAt) = _tokenGenerator.GenerateDeviceAccessToken(license.Id, device.Id, license.CustomerId);
        var refreshToken = JwtTokenGenerator.GenerateOpaqueToken();
        var refreshExpiresAt = now.Add(_tokenGenerator.RefreshTokenLifetime);

        _db.DeviceRefreshTokens.Add(new DeviceRefreshToken
        {
            Id = Guid.NewGuid(),
            LicenseId = license.Id,
            DeviceId = device.Id,
            TokenHash = JwtTokenGenerator.HashToken(refreshToken),
            ExpiresAt = refreshExpiresAt,
            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<DeviceTokenResult>.Success(new DeviceTokenResult(accessToken, accessExpiresAt, refreshToken, refreshExpiresAt));
    }
}
