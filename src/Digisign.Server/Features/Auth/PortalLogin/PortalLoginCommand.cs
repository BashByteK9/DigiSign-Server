using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Auth.PortalLogin;

public sealed record PortalLoginCommand(string Email, string Password) : IRequest<Result<PortalLoginResult>>;
