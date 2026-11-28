using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Domain.Entities;

public class Device
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string DeviceFingerprint { get; set; } = default!;
    public string? DeviceName { get; set; }
    public string? UserName { get; set; }
    public DateTimeOffset RegistrationDate { get; set; }
    public DeviceStatus Status { get; set; } = DeviceStatus.Active;
    public DateTimeOffset? StatusDate { get; set; }
    public string? Remarks { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? Updated { get; set; }

    public List<Activation> Activations { get; set; } = new();
}
