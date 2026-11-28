using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Features.Customers.UpdateCustomerStatus;

public sealed record UpdateCustomerStatusCommand(Guid CustomerId, CustomerStatus NewStatus, Guid ActorUserId) : IRequest<Result<bool>>;
