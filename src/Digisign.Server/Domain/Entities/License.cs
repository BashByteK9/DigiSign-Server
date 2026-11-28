using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Domain.Entities;

public class License
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public string? LicenseKeyValue { get; set; }
    public LicenseStatus Status { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsKeyDownloaded { get; set; }
    public DateTimeOffset? KeyDownloadedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? Updated { get; set; }

    public List<Activation> Activations { get; set; } = new();
    public List<Receipt> Receipts { get; set; } = new();
}
