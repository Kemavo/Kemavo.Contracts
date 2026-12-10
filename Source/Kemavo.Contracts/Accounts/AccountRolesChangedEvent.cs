namespace Kemavo.Contracts.Accounts;

/// <summary>
/// A role was given to the account or taken away. The event does not say which: read the current
/// roles from the account plugin. See <see cref="AccountCreatedEvent"/> for the rules shared by
/// all account events.
/// </summary>
/// <param name="UserId">The account whose roles changed.</param>
/// <param name="ChangedAt">When they changed.</param>
public sealed record AccountRolesChangedEvent(Guid UserId, DateTime ChangedAt);
