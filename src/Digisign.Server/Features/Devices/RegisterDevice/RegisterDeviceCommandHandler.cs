using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Devices.RegisterDevice;

public sealed class RegisterDeviceCommandHandler : IRequestHandler<RegisterDeviceCommand, Result<Guid>>
{
    private readonly AppDbContext _db;

    public RegisterDeviceCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<Guid>> Handle(RegisterDeviceCommand request, CancellationToken cancellationToken)
    {
        var alreadyExists = await _db.Devices.AnyAsync(
            d => d.CustomerId == request.CustomerId && d.DeviceFingerprint == request.DeviceFingerprint,
            cancellationToken);

        if (alreadyExists)
        {
            return Result<Guid>.Failure(ErrorCodes.DuplicateDevice, "A device with this fingerprint is already registered.");
        }

        var now = DateTimeOffset.UtcNow;
        var device = new Device
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            DeviceFingerprint = request.DeviceFingerprint,
            DeviceName = request.DeviceName,
            UserName = request.UserName,
            RegistrationDate = now,
            Status = DeviceStatus.Active,
            CreatedBy = request.ActorUserId,
            Created = now
        };
        _db.Devices.Add(device);

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "Device",
            EntityId = device.Id,
            Action = "Registered",
            Details = $"Fingerprint={request.DeviceFingerprint}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = request.CustomerId
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(device.Id);
    }
}
