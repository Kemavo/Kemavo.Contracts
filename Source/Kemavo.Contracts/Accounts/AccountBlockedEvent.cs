namespace Kemavo.Contracts.Accounts;

/// <summary>
/// An administrator blocked the account; its sessions are already revoked. An account blocked by
/// its warnings is reported by <see cref="AccountWarnedEvent"/> instead. See
/// <see cref="AccountCreatedEvent"/> for the rules shared by all account events.
/// </summary>
/// <param name="UserId">The account that was blocked.</param>
/// <param name="Until">When the block ends, or <see langword="null"/> when it has no end.</param>
/// <param name="Reason">
/// The reason the administrator gave, if any. Free text that may name a person: do not store it.
/// </param>
/// <param name="BlockedAt">When the account was blocked.</param>
public sealed record AccountBlockedEvent(Guid UserId, DateTime? Until, string? Reason, DateTime BlockedAt);
