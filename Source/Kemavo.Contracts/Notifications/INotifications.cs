using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Sends notifications: a plugin says that something happened, and the notifications plugin does
/// the rest. The notifications plugin implements it; every other plugin injects it.
/// </summary>
/// <remarks>
/// <para><b>Sending is one line:</b></para>
/// <code>
/// await notifications.SendAsync(ObservationNotifications.Important.Opened, Owner.User(userId), "Gas", "opened");
/// await notifications.SendAsync(ObservationNotifications.Important.Opened, [me, colleague], "Gas", "opened");
/// </code>
/// <para><b>Arguments are plain strings; the contract does not translate or format.</b> A
/// notification is stored as its template key (<see cref="NotificationType.Template"/>, for example
/// <c>"Observation {0} was {1}"</c>) and its arguments. The code that displays it translates the
/// template in the reader's culture, decides which arguments to translate as well, and fills the
/// placeholders. So the sender passes values that read the same in every culture: a name as it is
/// (<c>"Gas"</c>), a word as its translation key (<c>"opened"</c>), a number or a date formatted
/// invariantly (<c>count.ToString(CultureInfo.InvariantCulture)</c>, <c>at.ToString("O")</c>).</para>
/// <para><b>Everything after the send belongs to the notifications plugin:</b> expanding an
/// organization or a project into its members, sending each user one copy even when they are
/// reached twice (as themselves and as a member), applying their settings
/// (<see cref="NotificationRules.IsEnabled"/>), the push and the message to their contact
/// credential in their language, rate limits and costs, storage and read state.</para>
/// <para><b>Personal data.</b> Arguments are shown to the recipients and stored, so they may contain a
/// name. They never travel in the events, and the notifications plugin erases them with the account.</para>
/// </remarks>
public interface INotifications
{
	/// <summary>
	/// Sends a notification of <paramref name="type"/> to <paramref name="recipient"/>. Returns once
	/// the notification is accepted; delivery follows in the background.
	/// </summary>
	/// <param name="type">What happened: a generated <see cref="NotificationType"/>.</param>
	/// <param name="recipient">A user, or an organization or a project (its members).</param>
	/// <param name="arguments">The values of the template's <c>{0}</c>, <c>{1}</c>...: invariant, untranslated strings.</param>
	/// <exception cref="ArgumentException">The recipient is <see cref="Owner.Empty"/>, or an argument is null.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> lists <paramref name="type"/>.</exception>
	ValueTask SendAsync(NotificationType type, Owner recipient, params IReadOnlyList<string> arguments)
		=> SendAsync(new NotificationRequest(type, [recipient], arguments));

	/// <summary>
	/// Sends one notification of <paramref name="type"/> to several recipients. A user reached more
	/// than once gets it once.
	/// </summary>
	/// <param name="type">What happened: a generated <see cref="NotificationType"/>.</param>
	/// <param name="recipients">Users, organizations and projects; at least one.</param>
	/// <param name="arguments">The values of the template's placeholders: invariant, untranslated strings.</param>
	/// <exception cref="ArgumentException">There is no recipient, a recipient is <see cref="Owner.Empty"/>, or an argument is null.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> lists <paramref name="type"/>.</exception>
	ValueTask SendAsync(NotificationType type, IReadOnlyList<Owner> recipients, params IReadOnlyList<string> arguments)
		=> SendAsync(new NotificationRequest(type, recipients, arguments));

	/// <summary>Sends a notification with the optional parts: a link, an image, a subject, the time it happened.</summary>
	/// <param name="request">The notification.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">There is no recipient, a recipient is <see cref="Owner.Empty"/>, or an argument is null.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> lists the request's type.</exception>
	ValueTask SendAsync(NotificationRequest request, CancellationToken cancellationToken = default);
}
