namespace Kemavo.Contracts.Accounts;

/// <summary>
/// The closure a handler is called about.
/// </summary>
/// <param name="ClosureId">
/// Identifies this closure. An account can be closed more than once over time (a request that was
/// cancelled, a return with the recovery key), and each closure has its own id. It is the same on
/// every call about one closure, so it is a safe key for what a participant keeps or orders for it.
/// </param>
/// <param name="UserId">The account being closed.</param>
/// <param name="Kind">Whether the account is deleted or kept recoverable.</param>
/// <param name="RequestedAt">
/// When the user asked, in UTC. It does not change between calls, so it is safe as a cut-off, for
/// example "cancel what renews after this moment".
/// </param>
public sealed record AccountClosureContext(Guid ClosureId, Guid UserId, AccountClosureKind Kind, DateTime RequestedAt);
