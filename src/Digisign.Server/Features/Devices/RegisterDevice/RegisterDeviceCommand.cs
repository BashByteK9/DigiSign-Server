using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Devices.RegisterDevice;

public sealed record RegisterDeviceCommand(
    Guid CustomerId,
    string DeviceFingerprint,
    string? DeviceName,
    string? UserName,
    Guid ActorUserId
) : IRequest<Result<Guid>>;
