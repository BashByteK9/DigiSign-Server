using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Features.Licenses.ValidateLicense;

public sealed record ValidateLicenseResult(LicenseValidationStatus Status, DateOnly? ValidUntil);
