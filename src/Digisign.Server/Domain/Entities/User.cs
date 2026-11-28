using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? Updated { get; set; }

    public List<RefreshToken> RefreshTokens { get; set; } = new();
}
