namespace Digisign.Server.Common;

public static class ErrorCodes
{
    public const string NotFound = "NotFound";
    public const string DuplicateEmail = "DuplicateEmail";
    public const string InvalidCredentials = "InvalidCredentials";
    public const string DeviceConflict = "DeviceConflict";
    public const string DuplicateDevice = "DuplicateDevice";
    public const string LicenseExpired = "LicenseExpired";
    public const string LicenseRevoked = "LicenseRevoked";
    public const string NotEligible = "NotEligible";
    public const string InvalidStateTransition = "InvalidStateTransition";
    public const string InvalidToken = "InvalidToken";
    public const string Forbidden = "Forbidden";
    public const string ValidationFailed = "ValidationFailed";
}
