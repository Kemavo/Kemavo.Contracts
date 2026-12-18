using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification to send with <see cref="INotifications.SendAsync(NotificationRequest, CancellationToken)"/>,
/// when the short overload is not enough:
/// <code>
/// await notifications.SendAsync(new NotificationRequest(ObservationNotifications.Opened, owner, ["Gas", "opened"])
/// {
///     Link = $"observations/{observation.Id}",
///     Subject = $"observation:{observation.Id}",
/// });
/// </code>
/// </summary>
/// <param name="Type">What happened, as declared in the plugin's catalog.</param>
/// <param name="Recipient">A user, or an organization or a project (its members).</param>
/// <param name="Arguments">
/// The values of the template's <c>{0}</c>, <c>{1}</c>...: invariant, untranslated strings (a name,
/// a translation key, an invariantly formatted number). See <see cref="INotifications"/>.
/// </param>
public sealed record NotificationRequest(NotificationType Type, Owner Recipient, IReadOnlyList<string> Arguments)
{
	/// <summary>
	/// Where clicking the notification leads, or <see cref="Url.Empty"/> for nowhere. A relative
	/// address is a page of the site the user is on, counted from where that site is mounted:
	/// <c>"observations/42"</c> opens <c>/panel/observations/42</c> on a site mounted at
	/// <c>/panel</c>; a leading slash changes nothing. An absolute <c>http</c> or <c>https</c>
	/// address is used as it is.
	/// </summary>
	public Url Link { get; init; }

	/// <summary>
	/// What the notification is about, as a stable key, for example <c>"observation:42"</c>; null for
	/// nothing in particular. Notifications with the same type and subject may be grouped or collapsed
	/// by the code that displays them, and the notifications plugin may use it to drop duplicates.
	/// No personal data: it is stored and may be logged. At most 128 characters.
	/// </summary>
	public string? Subject { get; init; }

	/// <summary>When it happened, in UTC; null for now.</summary>
	public DateTime? OccurredAt { get; init; }
}
