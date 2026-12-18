using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification to send with <see cref="INotifications.SendAsync(NotificationRequest, CancellationToken)"/>,
/// when the short overloads are not enough:
/// <code>
/// await notifications.SendAsync(new NotificationRequest(ObservationNotifications.Important.Opened, [me, colleague], ["Gas", "opened"])
/// {
///     Link = $"observations/{observation.Id}",
///     Image = observation.IconUrl,
///     Subject = $"observation:{observation.Id}",
/// });
/// </code>
/// </summary>
/// <param name="Type">What happened: a generated <see cref="NotificationType"/>.</param>
/// <param name="Recipients">Users, organizations and projects; at least one. A user reached more than once gets it once.</param>
/// <param name="Arguments">
/// The values of the template's <c>{0}</c>, <c>{1}</c>...: invariant, untranslated strings (a name,
/// a translation key, an invariantly formatted number). See <see cref="INotifications"/>.
/// </param>
public sealed record NotificationRequest(NotificationType Type, IReadOnlyList<Owner> Recipients, IReadOnlyList<string> Arguments)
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
	/// A picture the bell shows next to the text, for example the avatar of the user who acted or the
	/// icon of the observation; <see cref="Url.Empty"/> for none (the bell may show the group's icon).
	/// Relative addresses work as for <see cref="Link"/>.
	/// </summary>
	public Url Image { get; init; }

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
