namespace Digisign.Server.Features.Receipts.CreateReceipt;

public sealed record CreateReceiptResult(Guid ReceiptId, bool LicenseUpgraded, Guid? UpgradedLicenseId, DateOnly? NewLicenseEndDate);
