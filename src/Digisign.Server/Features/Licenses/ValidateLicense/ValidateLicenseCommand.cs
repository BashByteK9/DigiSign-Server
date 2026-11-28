using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.ValidateLicense;

public sealed record ValidateLicenseCommand(string LicenseKeyValue, string DeviceFingerprint) : IRequest<Result<ValidateLicenseResult>>;
