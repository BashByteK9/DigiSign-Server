namespace Digisign.Server.Features.PartnerLicenseApi.CheckLicenseStatus;

// Field names/casing mirror the DigiSign desktop client's LicenseStatusResult exactly -
// this is the wire contract, not just an internal DTO.
public sealed record CheckLicenseStatusResult(
    string Status,
    string? CustomerId,
    string? ValidUntil,
    string? Message
);
