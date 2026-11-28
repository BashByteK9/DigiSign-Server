using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Devices.ListCustomerDevices;

public sealed record ListDevicesQuery(
    Guid? CustomerId,
    string? Search,
    int Skip,
    int Top
) : IRequest<Result<ListDevicesResult>>;
