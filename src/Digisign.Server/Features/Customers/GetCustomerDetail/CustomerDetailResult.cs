namespace Digisign.Server.Features.Customers.GetCustomerDetail;

public sealed record CustomerDetailResult(
    Guid CustomerId,
    string CustomerCode,
    string Status,
    string Email,
    string? CompanyName,
    string? Address,
    string? ContactPerson,
    string? Phone,
    DateTimeOffset Created,
    Guid? LicenseId,
    string? LicenseStatus,
    DateOnly? LicenseEndDate,
    int DeviceCount
);
