using Digisign.Server.Domain.Enums;

namespace Digisign.Server.Domain.Entities;

public class Customer
{
    public Guid Id { get; set; }
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public string CustomerCode { get; set; } = default!;
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? Updated { get; set; }

    public List<User> Users { get; set; } = new();
    public List<Device> Devices { get; set; } = new();
    public List<License> Licenses { get; set; } = new();
    public List<Receipt> Receipts { get; set; } = new();
}
