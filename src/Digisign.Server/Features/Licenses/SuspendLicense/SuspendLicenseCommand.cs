using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.SuspendLicense;

public sealed record SuspendLicenseCommand(Guid LicenseId, Guid ActorUserId, string? Reason) : IRequest<Result<bool>>;
