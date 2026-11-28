namespace Digisign.Server.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; }
    public string EntityName { get; set; } = default!;
    public Guid EntityId { get; set; }
    public string Action { get; set; } = default!;
    public string? Details { get; set; }
    public Guid? PerformedByUserId { get; set; }
    public DateTimeOffset PerformedAt { get; set; }
    public Guid? CustomerId { get; set; }
}
