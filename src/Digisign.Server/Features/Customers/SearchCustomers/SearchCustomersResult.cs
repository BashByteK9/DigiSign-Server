namespace Digisign.Server.Features.Customers.SearchCustomers;

public sealed record CustomerListItemDto(
    Guid Id,
    string CustomerCode,
    string? CompanyName,
    string Email,
    string Status,
    DateTimeOffset Created
);

public sealed record SearchCustomersResult(List<CustomerListItemDto> Items, int TotalCount);
