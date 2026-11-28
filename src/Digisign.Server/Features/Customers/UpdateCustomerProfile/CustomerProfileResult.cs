namespace Digisign.Server.Features.Customers.UpdateCustomerProfile;

public sealed record CustomerProfileResult(
    Guid CustomerId,
    string CustomerCode,
    string Email,
    string? CompanyName,
    string? Address,
    string? ContactPerson,
    string? Phone
);
