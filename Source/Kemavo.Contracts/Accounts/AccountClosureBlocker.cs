using Zonit.Extensions;

namespace Kemavo.Contracts.Accounts;

/// <summary>
/// One reason an account cannot be closed yet. Who reports it is the check's
/// <see cref="IAccountClosureParticipant.Name"/>; it is not repeated here.
/// </summary>
/// <param name="Code">
/// Stable code of the reason within the participant, for example <c>"positive-balance"</c>. It
/// never changes meaning.
/// </param>
/// <param name="Message">
/// Text shown to the user, saying what to do (a translation key). No personal data: it may be
/// logged.
/// </param>
/// <param name="ResolveUrl">
/// Where the user can settle it, or <see cref="Url.Empty"/> when there is no page.
/// <list type="bullet">
/// <item>A relative address is a page of the site the user is on, counted from where that site is
/// mounted: <c>"wallets/withdraw"</c> opens <c>/panel/wallets/withdraw</c> on a site mounted at
/// <c>/panel</c>. A leading slash changes nothing, so a plugin never needs to know the mount.</item>
/// <item>An absolute <c>http</c> or <c>https</c> address is used as it is, for example a payment
/// provider's customer portal.</item>
/// <item>Anything else is shown without a link.</item>
/// </list>
/// </param>
public sealed record AccountClosureBlocker(string Code, string Message, Url ResolveUrl);
