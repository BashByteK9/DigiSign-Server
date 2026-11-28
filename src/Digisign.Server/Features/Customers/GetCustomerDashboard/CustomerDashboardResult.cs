namespace Digisign.Server.Features.Customers.GetCustomerDashboard;

public sealed record CustomerDashboardResult(
    Guid LicenseId,
    string LicenseStatus,
    string? LicenseKeyValue,
    DateOnly StartDate,
    DateOnly EndDate,
    int DaysRemaining,
    bool CanDownloadLicenseKey,
    Guid? ActiveDeviceId,
    string? ActiveDeviceName,
    int DeviceCount
);
