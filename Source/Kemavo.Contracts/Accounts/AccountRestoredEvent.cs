namespace Kemavo.Contracts.Accounts;

/// <summary>
/// The owner reopened a <see cref="AccountClosureKind.Recoverable"/> account with its recovery
/// key; it is active again under a new name. See <see cref="AccountCreatedEvent"/> for the rules
/// shared by all account events.
/// </summary>
/// <remarks>
/// A plugin that has to reactivate what it kept implements <see cref="IAccountClosureHandler.RestoredAsync"/>.
/// </remarks>
/// <param name="ClosureId">The closure the account came back from.</param>
/// <param name="UserId">The account that came back.</param>
/// <param name="Name">The display name the owner chose on return. Personal data.</param>
/// <param name="RestoredAt">When the account was reopened.</param>
public sealed record AccountRestoredEvent(Guid ClosureId, Guid UserId, string Name, DateTime RestoredAt);
