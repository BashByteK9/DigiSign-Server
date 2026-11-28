using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Features.Auth.DeviceToken;

namespace Digisign.Server.Features.Auth.RefreshDeviceToken;

public sealed record RefreshDeviceTokenCommand(string RefreshToken) : IRequest<Result<DeviceTokenResult>>;
