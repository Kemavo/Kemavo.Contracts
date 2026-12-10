namespace Kemavo.Contracts.Accounts;

/// <summary>
/// A warning was issued to the account. See <see cref="AccountCreatedEvent"/> for the rules shared
/// by all account events.
/// </summary>
/// <param name="UserId">The account that was warned.</param>
/// <param name="WarningId">The warning.</param>
/// <param name="Percent">The weight of this warning, in percent.</param>
/// <param name="ActivePercent">The sum of the account's active warnings, this one included.</param>
/// <param name="Blocked">
/// True when this warning took the account to the blocking threshold. No
/// <see cref="AccountBlockedEvent"/> follows in that case: that event is for a block set by hand.
/// </param>
/// <param name="WarnedAt">When the warning was issued.</param>
public sealed record AccountWarnedEvent(Guid UserId, Guid WarningId, int Percent, int ActivePercent, bool Blocked, DateTime WarnedAt);
