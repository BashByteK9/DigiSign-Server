using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.AuditLogs.ListAuditLogs;

public sealed record ListAuditLogsQuery(
    int Skip,
    int Top,
    string? EntityName,
    string? Action,
    Guid? CustomerId,
    DateOnly? FromDate,
    DateOnly? ToDate
) : IRequest<Result<ListAuditLogsResult>>;
