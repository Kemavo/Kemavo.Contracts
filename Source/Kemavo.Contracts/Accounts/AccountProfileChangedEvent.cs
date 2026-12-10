namespace Kemavo.Contracts.Accounts;

/// <summary>
/// The account's name, culture, country, profile fields or avatar changed. The event does not say
/// which: read the current values from the account plugin. See <see cref="AccountCreatedEvent"/>
/// for the rules shared by all account events.
/// </summary>
/// <param name="UserId">The account that changed.</param>
/// <param name="ChangedAt">When it changed.</param>
public sealed record AccountProfileChangedEvent(Guid UserId, DateTime ChangedAt);
