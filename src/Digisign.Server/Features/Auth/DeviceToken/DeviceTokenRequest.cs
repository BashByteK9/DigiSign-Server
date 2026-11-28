namespace Digisign.Server.Features.Auth.DeviceToken;

public sealed record DeviceTokenRequest(string LicenseKeyValue, string DeviceFingerprint, string? DeviceName, string? UserName);
