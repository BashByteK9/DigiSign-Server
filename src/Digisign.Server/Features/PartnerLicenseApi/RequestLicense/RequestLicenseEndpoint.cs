using System.Security.Cryptography;
using System.Text;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Endpoints;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Digisign.Server.Features.PartnerLicenseApi.RequestLicense;

public sealed record RequestLicenseRequest(
    string? Product, string? CompanyName, string? ContactPerson, string? Email, string? Phone, string? Address,
    string? DeviceId, string? DeviceName, string? AppVersion);

public sealed record RequestLicenseResponse(string LicenseKey, string CustomerCode, string Status);

// Registration sent by an app (BankWiSE) instead of the website form: the same Company + Customer + License
// (PendingApproval, shown on /admin/licenses) as RegisterCustomer, but with no portal user or password. The PC
// that asked is saved as a Device, and the licence key is returned so the app can poll /license-status/.
// Authenticated with the same X-Api-Key as /license-status/.
// The product is the BankWiSE edition, and BankWiSE keys and customer codes start with it (website/DigiSign ones
// with "LIC-"/"CUS-"): "BWES-" for an employee society, "BWCS-" for a credit society. They stand out on
// /admin/licenses, and BankWiSE accepts only these keys, so a DigiSign key never unlocks BankWiSE.
public sealed class RequestLicenseEndpoint : IEndpoint
{
    private static readonly string[] Products = ["BWES", "BWCS"];

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/license-requests/", async (
            RequestLicenseRequest dto, HttpContext httpContext, IOptions<PartnerApiOptions> options, AppDbContext db, CancellationToken cancellationToken) =>
        {
            if (!IsAuthorized(httpContext, options.Value.ApiKey))
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(dto.CompanyName) || string.IsNullOrWhiteSpace(dto.Email) || !dto.Email.Contains('@') ||
                string.IsNullOrWhiteSpace(dto.DeviceId))
            {
                return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Name, a valid email and the device id are required.");
            }

            var product = dto.Product?.Trim().ToUpperInvariant();
            if (!Products.Contains(product))
            {
                return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Choose the society type: BWES (employee society) or BWCS (credit society).");
            }

            var prefix = product + "-";
            var email = dto.Email.Trim().ToLowerInvariant();
            var deviceId = dto.DeviceId.Trim();

            // The same PC sending the same registration again (e.g. after a network error) gets its key back
            var existing = await db.Licenses
                .Where(l => l.Customer!.Company != null && l.Customer.Company.Email == email
                            && l.Customer.Devices.Any(d => d.DeviceFingerprint == deviceId))
                .Select(l => new { l.LicenseKeyValue, l.Customer!.CustomerCode, l.Status })
                .FirstOrDefaultAsync(cancellationToken);
            if (existing is not null)
            {
                var status = existing.Status == LicenseStatus.PendingApproval ? "Pending" : existing.Status.ToString();
                return Results.Ok(new RequestLicenseResponse(existing.LicenseKeyValue!, existing.CustomerCode, status));
            }

            // One email = one customer, as on the website
            if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken) ||
                await db.Companies.AnyAsync(c => c.Email == email, cancellationToken))
            {
                return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "This email is already registered. Use another email or contact support.");
            }

            var now = DateTimeOffset.UtcNow;
            var today = DateOnly.FromDateTime(now.UtcDateTime);

            var company = new Company
            {
                Id = Guid.NewGuid(),
                Name = dto.CompanyName.Trim(),
                ContactPerson = dto.ContactPerson?.Trim(),
                Phone = dto.Phone?.Trim(),
                Address = dto.Address?.Trim(),
                Email = email,
                Created = now
            };
            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                CompanyId = company.Id,
                CustomerCode = (prefix + Guid.NewGuid().ToString("N")[..8]).ToUpperInvariant(),     // BWES-1A2B3C4D
                Status = CustomerStatus.Active,
                Created = now
            };
            var license = new License
            {
                Id = Guid.NewGuid(),
                CustomerId = customer.Id,
                LicenseKeyValue = (prefix + Guid.NewGuid().ToString("N")[..12]).ToUpperInvariant(), // BWCS-8F2A1C9D4E7B
                // as in RegisterCustomer: the real dates are set when an admin approves
                Status = LicenseStatus.PendingApproval,
                StartDate = today,
                EndDate = today,
                Created = now
            };
            db.Companies.Add(company);
            db.Customers.Add(customer);
            db.Licenses.Add(license);
            // the PC that asked: after approval, /license-status/ binds the licence to it
            db.Devices.Add(new Device
            {
                Id = Guid.NewGuid(),
                CustomerId = customer.Id,
                DeviceFingerprint = deviceId,
                DeviceName = dto.DeviceName?.Trim(),
                RegistrationDate = now,
                Status = DeviceStatus.Active,
                Remarks = $"{product} {dto.AppVersion}".Trim(),
                Created = now
            });
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                EntityName = "License",
                EntityId = license.Id,
                Action = "Created",
                Details = $"Requested by {product} {dto.AppVersion} from {dto.DeviceName} for {company.Name} ({email}) - awaiting admin approval.",
                PerformedAt = now,
                CustomerId = customer.Id
            });
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(new RequestLicenseResponse(license.LicenseKeyValue, customer.CustomerCode, "Pending"));
        })
        .AllowAnonymous()
        .WithTags("Partner License API");
    }

    // the same X-Api-Key check as CheckLicenseStatusEndpoint
    private static bool IsAuthorized(HttpContext httpContext, string? configuredKey)
    {
        if (string.IsNullOrEmpty(configuredKey) ||
            !httpContext.Request.Headers.TryGetValue("X-Api-Key", out var provided) || provided.Count == 0)
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(provided[0] ?? string.Empty);
        var configuredBytes = Encoding.UTF8.GetBytes(configuredKey);
        return providedBytes.Length == configuredBytes.Length && CryptographicOperations.FixedTimeEquals(providedBytes, configuredBytes);
    }
}
