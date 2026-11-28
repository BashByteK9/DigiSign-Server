namespace Digisign.Server.Features.Receipts.ListReceiptsForCustomer;

public sealed record ReceiptListItemDto(
    Guid Id,
    Guid CustomerId,
    string CustomerCode,
    decimal Amount,
    DateOnly ReceiptDate,
    string ReferenceNumber,
    string PaymentMode,
    Guid? LicenseId,
    DateTimeOffset Created
);

public sealed record ListReceiptsResult(List<ReceiptListItemDto> Items, int TotalCount);
