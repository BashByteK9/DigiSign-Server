using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.EditLicenseEndDate;

public sealed record EditLicenseEndDateCommand(Guid LicenseId, Guid ActorUserId, DateOnly NewEndDate) : IRequest<Result<bool>>;
