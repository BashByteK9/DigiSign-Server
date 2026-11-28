using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.DownloadLicenseKey;

public sealed record DownloadLicenseKeyCommand(Guid LicenseId, Guid? RequestingCustomerId, Guid ActorUserId) : IRequest<Result<DownloadLicenseKeyResult>>;
