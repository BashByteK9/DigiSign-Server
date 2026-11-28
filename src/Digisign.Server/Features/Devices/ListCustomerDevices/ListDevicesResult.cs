namespace Digisign.Server.Features.Devices.ListCustomerDevices;

public sealed record DeviceListItemDto(
    Guid Id,
    Guid CustomerId,
    string CustomerCode,
    string DeviceFingerprint,
    string? DeviceName,
    string? UserName,
    DateTimeOffset RegistrationDate,
    string Status,
    Guid? ActiveLicenseId
);

public sealed record ListDevicesResult(List<DeviceListItemDto> Items, int TotalCount);
