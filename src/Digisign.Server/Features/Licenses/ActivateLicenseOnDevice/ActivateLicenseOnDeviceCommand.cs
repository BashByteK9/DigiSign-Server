using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.ActivateLicenseOnDevice;

public sealed record ActivateLicenseOnDeviceCommand(
    Guid LicenseId,
    Guid DeviceId,
    Guid? ActorUserId
) : IRequest<Result<ActivateLicenseOnDeviceResult>>;
