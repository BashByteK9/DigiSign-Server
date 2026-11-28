using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.PartnerLicenseApi.CheckLicenseStatus;

public sealed record CheckLicenseStatusCommand(
    string LicenseKey,
    string DeviceId,
    string? DeviceName,
    string? UserName
) : IRequest<Result<CheckLicenseStatusResult>>;
