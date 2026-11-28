using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Customers.GetCustomerDashboard;

public sealed record GetCustomerDashboardQuery(Guid CustomerId) : IRequest<Result<CustomerDashboardResult>>;
