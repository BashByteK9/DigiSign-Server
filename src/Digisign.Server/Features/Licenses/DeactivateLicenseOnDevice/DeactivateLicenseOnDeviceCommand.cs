using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.DeactivateLicenseOnDevice;

public sealed record DeactivateLicenseOnDeviceCommand(
    Guid LicenseId,
    Guid DeviceId,
    Guid? ActorUserId,
    bool ForcedByAdmin
) : IRequest<Result<bool>>;
