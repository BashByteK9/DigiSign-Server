namespace Digisign.Server.Domain.Entities;

public class Company
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? GstNumber { get; set; }
    public string? PanNumber { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? Updated { get; set; }

    public List<Customer> Customers { get; set; } = new();
}
