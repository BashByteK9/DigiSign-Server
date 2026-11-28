using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Auth.DeviceToken;

public sealed record DeviceTokenCommand(
    string LicenseKeyValue,
    string DeviceFingerprint,
    string? DeviceName,
    string? UserName
) : IRequest<Result<DeviceTokenResult>>;
