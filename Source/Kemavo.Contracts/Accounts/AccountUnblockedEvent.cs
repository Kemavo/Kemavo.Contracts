namespace Kemavo.Contracts.Accounts;

/// <summary>
/// An administrator lifted the account's block. A block that runs out on its own raises nothing.
/// See <see cref="AccountCreatedEvent"/> for the rules shared by all account events.
/// </summary>
/// <param name="UserId">The account that was unblocked.</param>
/// <param name="UnblockedAt">When the block was lifted.</param>
public sealed record AccountUnblockedEvent(Guid UserId, DateTime UnblockedAt);
