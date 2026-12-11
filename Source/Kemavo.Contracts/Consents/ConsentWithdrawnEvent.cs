namespace Kemavo.Contracts.Consents;

/// <summary>
/// A user withdrew a consent, or it was withdrawn because the account was closed. Stop what the
/// consent allowed (mailing, for example) right away. Published by the account plugin after the
/// decision was saved, with the same rules as the account events.
/// </summary>
/// <param name="UserId">The account.</param>
/// <param name="Key">The consent's key.</param>
/// <param name="At">When the consent was withdrawn.</param>
public sealed record ConsentWithdrawnEvent(Guid UserId, string Key, DateTime At);
