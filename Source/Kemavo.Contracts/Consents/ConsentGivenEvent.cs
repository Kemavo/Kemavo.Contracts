namespace Kemavo.Contracts.Consents;

/// <summary>
/// A user gave a consent or accepted the terms: when signing up, in the settings, or in the window
/// shown after signing in. Published by the account plugin after the decision was saved, with the
/// same rules as the account events (in-process, not guaranteed, ids only, UTC).
/// </summary>
/// <param name="UserId">The account.</param>
/// <param name="Key">The consent's key, for example <c>newsletter</c>.</param>
/// <param name="Version">The version of the text the user agreed to.</param>
/// <param name="At">When the decision was made.</param>
public sealed record ConsentGivenEvent(Guid UserId, string Key, int Version, DateTime At);
