using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Sends notifications: a plugin says that something happened, and the notifications plugin
/// decides who gets it on which channel. The notifications plugin implements it; every other
/// plugin injects it.
/// </summary>
/// <remarks>
/// <para><b>Sending is one line:</b></para>
/// <code>
/// await notifications.SendAsync(ObservationNotifications.Opened, Owner.User(userId), "Gas", "opened");
/// </code>
/// <para><b>Arguments are plain strings; the contract does not translate or format.</b> A
/// notification is stored as its template key (<see cref="NotificationType.Template"/>, for example
/// <c>"Observation {0} was {1}"</c>) and its arguments. The code that displays it (the bell, the
/// push plugin, the e-mail plugin) translates the template in the reader's culture, decides which
/// arguments to translate as well, and fills the placeholders. So the sender passes values that
/// read the same in every culture:</para>
/// <list type="bullet">
/// <item>a name as it is: <c>"Gas"</c>;</item>
/// <item>a word to translate as its translation key: <c>"opened"</c>;</item>
/// <item>a number or a date already formatted invariantly:
/// <c>count.ToString(CultureInfo.InvariantCulture)</c>, <c>at.ToString("O")</c>.</item>
/// </list>
/// <para><b>Recipients.</b> An <see cref="Owner"/>: a user, or an organization or a project, which
/// reaches their members. Every user who receives a notification gets their own copy, with its own
/// id and read state, and the channels that user's preferences allow.</para>
/// <para><b>Channels.</b> For each recipient and channel the notifications plugin applies the type's
/// <see cref="ChannelPolicy"/> and the user's choices with <see cref="NotificationRules.IsEnabled"/>,
/// then hands the notification to <see cref="INotificationPushChannel"/> and
/// <see cref="INotificationEmailChannel"/>. Rate limits, digests and the cost of e-mail and push
/// belong to the notifications plugin, not to the sender or to this contract.</para>
/// <para><b>Personal data.</b> Arguments are shown to the recipient and stored with the notification,
/// so they may contain a name. They never travel in the events, and the notifications plugin erases
/// them with the account (<see cref="Accounts.IPersonalDataEraser"/>).</para>
/// </remarks>
public interface INotifications
{
	/// <summary>
	/// Sends a notification of <paramref name="type"/> to <paramref name="recipient"/>. Returns once
	/// the notification is stored; push and e-mail follow in the background.
	/// </summary>
	/// <param name="type">What happened, as declared in the plugin's catalog.</param>
	/// <param name="recipient">A user, or an organization or a project (its members).</param>
	/// <param name="arguments">The values of the template's <c>{0}</c>, <c>{1}</c>...: invariant, untranslated strings.</param>
	/// <exception cref="ArgumentException"><paramref name="recipient"/> is <see cref="Owner.Empty"/>, or an argument is null.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> lists <paramref name="type"/>.</exception>
	ValueTask SendAsync(NotificationType type, Owner recipient, params IReadOnlyList<string> arguments)
		=> SendAsync(new NotificationRequest(type, recipient, arguments));

	/// <summary>
	/// Sends a notification with the optional parts: a link, a subject, the time it happened.
	/// </summary>
	/// <param name="request">The notification.</param>
	/// <param name="cancellationToken">Cancels the send before it is stored.</param>
	/// <exception cref="ArgumentException">The request's recipient is <see cref="Owner.Empty"/>, or an argument is null.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> lists the request's type.</exception>
	ValueTask SendAsync(NotificationRequest request, CancellationToken cancellationToken = default);
}
