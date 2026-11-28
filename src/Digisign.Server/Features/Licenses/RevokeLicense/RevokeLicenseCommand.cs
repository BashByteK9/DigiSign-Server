using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.RevokeLicense;

public sealed record RevokeLicenseCommand(Guid LicenseId, Guid ActorUserId) : IRequest<Result<bool>>;
