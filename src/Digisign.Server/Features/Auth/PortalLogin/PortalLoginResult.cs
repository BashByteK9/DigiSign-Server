using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Features.Auth.PortalLogin;

public sealed record PortalLoginResult(Guid UserId, string Email, UserRole Role, Guid? CustomerId);
