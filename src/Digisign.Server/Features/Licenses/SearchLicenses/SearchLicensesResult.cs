namespace Digisign.Server.Features.Licenses.SearchLicenses;

public sealed record LicenseListItemDto(
    Guid Id,
    Guid CustomerId,
    string CustomerCode,
    string? LicenseKeyValue,
    string Status,
    DateOnly StartDate,
    DateOnly EndDate,
    bool HasActiveDevice
);

public sealed record SearchLicensesResult(List<LicenseListItemDto> Items, int TotalCount);
