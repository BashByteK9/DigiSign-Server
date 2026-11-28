namespace Digisign.Server.Domain.Entities;

public class Activation
{
    public Guid Id { get; set; }
    public Guid LicenseId { get; set; }
    public License? License { get; set; }
    public Guid DeviceId { get; set; }
    public Device? Device { get; set; }
    public DateTimeOffset ActivatedAt { get; set; }
    public DateTimeOffset? DeactivatedAt { get; set; }
    public Guid? ActivatedByUserId { get; set; }
    public Guid? DeactivatedByUserId { get; set; }
    public string? DeactivationReason { get; set; }
}
