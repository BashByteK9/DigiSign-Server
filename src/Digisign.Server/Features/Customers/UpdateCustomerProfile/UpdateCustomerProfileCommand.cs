using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Customers.UpdateCustomerProfile;

public sealed record UpdateCustomerProfileCommand(
    Guid CustomerId,
    string? CompanyName,
    string? Address,
    string? ContactPerson,
    string? Phone,
    Guid ActorUserId
) : IRequest<Result<bool>>;
