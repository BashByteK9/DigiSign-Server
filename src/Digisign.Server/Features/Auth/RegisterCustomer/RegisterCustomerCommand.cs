using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Auth.RegisterCustomer;

public sealed record RegisterCustomerCommand(
    string? CompanyName,
    string? ContactPerson,
    string Email,
    string Password,
    string? Phone,
    Guid? ActorUserId
) : IRequest<Result<RegisterCustomerResult>>;
