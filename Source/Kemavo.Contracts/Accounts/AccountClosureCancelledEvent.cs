namespace Kemavo.Contracts.Accounts;

/// <summary>
/// The owner kept the account during the grace period; it is active again. See
/// <see cref="AccountCreatedEvent"/> for the rules shared by all account events.
/// </summary>
/// <remarks>
/// A plugin that has to undo what it froze implements <see cref="IAccountClosureHandler.CancelledAsync"/>.
/// </remarks>
/// <param name="ClosureId">The closure that was cancelled.</param>
/// <param name="UserId">The account that was kept.</param>
/// <param name="CancelledAt">When the owner kept it.</param>
public sealed record AccountClosureCancelledEvent(Guid ClosureId, Guid UserId, DateTime CancelledAt);
