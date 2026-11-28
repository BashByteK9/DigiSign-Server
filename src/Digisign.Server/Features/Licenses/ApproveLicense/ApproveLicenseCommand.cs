using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.ApproveLicense;

public sealed record ApproveLicenseCommand(Guid LicenseId, Guid ActorUserId, DateOnly EndDate) : IRequest<Result<bool>>;
