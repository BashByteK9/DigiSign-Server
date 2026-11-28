using Digisign.Server.Common;
using Digisign.Server.Common.Auth;
using Digisign.Server.Common.Mediator;
using Digisign.Server.Data;
using Digisign.Server.Domain.Entities;
using Digisign.Server.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Digisign.Server.Features.Auth.RegisterCustomer;

public sealed class RegisterCustomerCommandHandler : IRequestHandler<RegisterCustomerCommand, Result<RegisterCustomerResult>>
{
    private readonly AppDbContext _db;

    public RegisterCustomerCommandHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<RegisterCustomerResult>> Handle(RegisterCustomerCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var emailTaken = await _db.Users.AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
        if (emailTaken)
        {
            return Result<RegisterCustomerResult>.Failure(ErrorCodes.DuplicateEmail, "An account with this email already exists.");
        }

        var now = DateTimeOffset.UtcNow;

        Company? company = null;
        if (!string.IsNullOrWhiteSpace(request.CompanyName))
        {
            company = new Company
            {
                Id = Guid.NewGuid(),
                Name = request.CompanyName.Trim(),
                ContactPerson = request.ContactPerson,
                Phone = request.Phone,
                Email = normalizedEmail,
                CreatedBy = request.ActorUserId,
                Created = now
            };
            _db.Companies.Add(company);
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            CompanyId = company?.Id,
            CustomerCode = $"CUS-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
            Status = CustomerStatus.Active,
            CreatedBy = request.ActorUserId,
            Created = now
        };
        _db.Customers.Add(customer);

        var user = new User
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            Email = normalizedEmail,
            PasswordHash = PasswordHasher.Hash(request.Password),
            Role = UserRole.CustomerUser,
            IsActive = true,
            CreatedBy = request.ActorUserId,
            Created = now
        };
        _db.Users.Add(user);

        var trialStart = DateOnly.FromDateTime(now.UtcDateTime);
        var license = new License
        {
            Id = Guid.NewGuid(),
            CustomerId = customer.Id,
            LicenseKeyValue = $"LIC-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            // The real trial window is stamped on when an admin approves - these are
            // placeholders so the non-nullable date columns have something to hold.
            Status = LicenseStatus.PendingApproval,
            StartDate = trialStart,
            EndDate = trialStart,
            CreatedBy = request.ActorUserId,
            Created = now
        };
        _db.Licenses.Add(license);

        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "Customer",
            EntityId = customer.Id,
            Action = "Created",
            Details = $"Email={normalizedEmail}",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = customer.Id
        });
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityName = "License",
            EntityId = license.Id,
            Action = "Created",
            Details = "Registered - awaiting admin approval.",
            PerformedByUserId = request.ActorUserId,
            PerformedAt = now,
            CustomerId = customer.Id
        });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<RegisterCustomerResult>.Success(new RegisterCustomerResult(user.Id, customer.Id, user.Email, user.Role));
    }
}
