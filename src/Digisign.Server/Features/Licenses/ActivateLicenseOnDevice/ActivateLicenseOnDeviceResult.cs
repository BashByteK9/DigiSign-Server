namespace Digisign.Server.Features.Licenses.ActivateLicenseOnDevice;

public sealed record ActivateLicenseOnDeviceResult(Guid ActivationId, DateTimeOffset ActivatedAt);
