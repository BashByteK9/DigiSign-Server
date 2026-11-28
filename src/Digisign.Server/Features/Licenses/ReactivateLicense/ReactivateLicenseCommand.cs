using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.ReactivateLicense;

public sealed record ReactivateLicenseCommand(Guid LicenseId, Guid ActorUserId) : IRequest<Result<bool>>;
