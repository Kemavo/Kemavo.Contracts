namespace Kemavo.Contracts.Consents;

/// <summary>
/// Asks the account plugin about the consents of users: a newsletter, marketing, the terms. A
/// consent is named by its key, a short lower-case slug such as <c>newsletter</c>, which never
/// changes. The account plugin implements it; other plugins inject it.
/// </summary>
/// <remarks>
/// <para>A user <i>holds</i> a consent when their newest decision on it gives it, that decision
/// still counts (no version of the text that asks everyone again has taken effect since) and the
/// consent is still in use. Never asked is not consent: such a user does not hold it.</para>
/// <para>Ask right before acting, for example before every mailing, rather than keeping the answer:
/// a user may withdraw at any time, and <see cref="ConsentWithdrawnEvent"/> is a notice, not a
/// guarantee. An unknown key is answered as held by nobody.</para>
/// </remarks>
public interface IConsents
{
	/// <summary>Whether the user holds the consent now.</summary>
	/// <param name="userId">The account.</param>
	/// <param name="key">The consent's key, for example <c>newsletter</c>.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<bool> HasAsync(Guid userId, string key, CancellationToken cancellationToken = default);

	/// <summary>
	/// The users who hold the consent now, a page at a time in a stable order: pass the last id of a
	/// page as <paramref name="after"/> for the next one. An empty page is the end.
	/// </summary>
	/// <param name="key">The consent's key.</param>
	/// <param name="after">The last id of the previous page; null for the first page.</param>
	/// <param name="take">The size of a page, 1-1000.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<IReadOnlyList<Guid>> HoldersAsync(string key, Guid? after, int take, CancellationToken cancellationToken = default);
}
