using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.RejectLicense;

public sealed record RejectLicenseCommand(Guid LicenseId, Guid ActorUserId, string? Reason) : IRequest<Result<bool>>;
