using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Domain.Entities;

public class Receipt
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? LicenseId { get; set; }
    public License? License { get; set; }
    public decimal Amount { get; set; }
    public DateOnly ReceiptDate { get; set; }
    public string ReferenceNumber { get; set; } = default!;
    public PaymentMode PaymentMode { get; set; }
    public string? Remarks { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? Updated { get; set; }
}
