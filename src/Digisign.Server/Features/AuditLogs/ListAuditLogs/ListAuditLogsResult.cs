namespace Digisign.Server.Features.AuditLogs.ListAuditLogs;

public sealed record AuditLogItemDto(
    Guid Id,
    string EntityName,
    Guid EntityId,
    string Action,
    string? Details,
    string? CustomerCode,
    DateTimeOffset PerformedAt
);

public sealed record ListAuditLogsResult(List<AuditLogItemDto> Items, int TotalCount);
