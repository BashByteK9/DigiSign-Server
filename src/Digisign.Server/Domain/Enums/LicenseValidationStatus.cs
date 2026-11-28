namespace Digisign.Server.Domain.Enums;

public enum LicenseValidationStatus
{
    Valid,
    NotActivated,
    DeviceMismatch,
    Expired,
    Revoked,
    Invalid
}
