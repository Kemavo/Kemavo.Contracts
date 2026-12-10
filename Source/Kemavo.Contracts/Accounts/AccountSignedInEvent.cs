namespace Kemavo.Contracts.Accounts;

/// <summary>
/// A new session was created for the account. See <see cref="AccountCreatedEvent"/> for the rules
/// shared by all account events.
/// </summary>
/// <param name="UserId">The account that signed in.</param>
/// <param name="SessionId">The session that was created.</param>
/// <param name="Method">
/// How the owner proved who they are, by the name the account plugin gives the method, for
/// example <c>"EmailCode"</c> or <c>"Password"</c>. New methods appear without a change to this
/// record: compare with the values you know and ignore the rest.
/// </param>
/// <param name="SignedInAt">When the session was created.</param>
public sealed record AccountSignedInEvent(Guid UserId, Guid SessionId, string Method, DateTime SignedInAt);
