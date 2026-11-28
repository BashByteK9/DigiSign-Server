using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Features.Auth.RegisterCustomer;

public sealed record RegisterCustomerResult(Guid UserId, Guid CustomerId, string Email, UserRole Role);
