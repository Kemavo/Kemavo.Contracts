namespace Kemavo.Contracts.Accounts;

/// <summary>
/// The owner asked to close the account. It is frozen and its sessions are revoked; nothing is
/// erased before <paramref name="DueAt"/>. See <see cref="AccountCreatedEvent"/> for the rules
/// shared by all account events.
/// </summary>
/// <remarks>
/// For notices and counters. A plugin that has to act on the request (freeze renewals, stop
/// top-ups) implements <see cref="IAccountClosureHandler.RequestedAsync"/>, whose failure is put
/// on the closure's record.
/// </remarks>
/// <param name="ClosureId">The closure, as in <see cref="AccountClosureContext.ClosureId"/>.</param>
/// <param name="UserId">The account to be closed.</param>
/// <param name="Kind">Whether it will be deleted or kept recoverable.</param>
/// <param name="RequestedAt">When the owner asked.</param>
/// <param name="DueAt">When the grace period ends and the closure is carried out.</param>
public sealed record AccountClosureRequestedEvent(Guid ClosureId, Guid UserId, AccountClosureKind Kind, DateTime RequestedAt, DateTime DueAt);
