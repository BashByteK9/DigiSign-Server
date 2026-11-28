using Digisign.Server.Common;
using Digisign.Server.Common.Mediator;

namespace Digisign.Server.Features.Licenses.ExpireDueLicenses;

public sealed record ExpireDueLicensesCommand : IRequest<Result<ExpireDueLicensesResult>>;
