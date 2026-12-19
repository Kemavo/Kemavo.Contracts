using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Sends notifications: a plugin says that something happened, and the notifications plugin does
/// the rest. The notifications plugin implements it; every other plugin injects it.
/// </summary>
/// <remarks>
/// <code>
/// var opened = ObservationNotifications.Important.Opened.Create(name: "Gas", state: "opened", slug: "gas-1");
///
/// await notifications.SendAsync(opened, Owner.User(userId));           // one recipient
/// await notifications.SendAsync(opened, [me, colleague, project]);     // several
/// await notifications.BroadcastAsync(opened);                          // every user
/// await notifications.BroadcastAsync(opened, SubscriptionAudiences.Active);   // an audience
/// </code>
/// <para><b>Everything after the send belongs to the notifications plugin:</b> checking the message
/// against the type's placeholders, expanding an organization or a project into its members,
/// sending each user one copy even when they are reached twice, applying their settings, the push
/// and the message to their contact credential in their language, rate limits and costs, storage,
/// seen and read state.</para>
/// <para><b>Broadcasts</b> (to everyone or to an <see cref="INotificationAudience"/>) return as soon as
/// they are accepted. The notifications plugin streams the users in the background, filters them by
/// their settings in batches and delivers; how it does so is its choice. The copies it stores have
/// <see cref="Notification.Recipient"/> = <see cref="Owner.Empty"/>.</para>
/// <para><b>Everyone is a separate method.</b> <see cref="Owner"/> is a struct whose default is
/// <see cref="Owner.Empty"/>; if an empty owner meant "everyone", one forgotten assignment would
/// become a mass send. So an empty owner is an error, and only <see cref="BroadcastAsync(NotificationMessage, CancellationToken)"/> reaches
/// every user.</para>
/// <para><b>Personal data.</b> Values are shown to the recipients and stored, so they may contain a
/// name. They never travel in the events, and the notifications plugin erases them with the account.</para>
/// </remarks>
public interface INotifications
{
	/// <summary>Sends <paramref name="message"/> to one recipient. Returns once it is accepted; delivery follows in the background.</summary>
	/// <param name="message">The notification, from a generated <c>Create</c> method.</param>
	/// <param name="recipient">A user, or an organization or a project (its members).</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">The recipient is <see cref="Owner.Empty"/>, or the values do not match the type's placeholders.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> has the message's type.</exception>
	ValueTask SendAsync(NotificationMessage message, Owner recipient, CancellationToken cancellationToken = default)
		=> SendAsync(message, [recipient], cancellationToken);

	/// <summary>Sends <paramref name="message"/> to several recipients; a user reached more than once gets it once.</summary>
	/// <param name="message">The notification, from a generated <c>Create</c> method.</param>
	/// <param name="recipients">Users, organizations and projects; at least one.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">There is no recipient, one is <see cref="Owner.Empty"/>, or the values do not match the type's placeholders.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> has the message's type.</exception>
	ValueTask SendAsync(NotificationMessage message, IReadOnlyList<Owner> recipients, CancellationToken cancellationToken = default);

	/// <summary>
	/// Sends <paramref name="message"/> to every user, each on the channels their settings allow. For
	/// announcements to all, such as planned maintenance; anything addressed to someone uses <c>SendAsync</c>.
	/// </summary>
	/// <param name="message">The notification, from a generated <c>Create</c> method.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">The values do not match the type's placeholders.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> has the message's type.</exception>
	ValueTask BroadcastAsync(NotificationMessage message, CancellationToken cancellationToken = default);

	/// <summary>
	/// Sends <paramref name="message"/> to the members of an <see cref="INotificationAudience"/>, each on
	/// the channels their settings allow, for example to every user with an active subscription.
	/// Returns once it is accepted; the audience is streamed in the background.
	/// </summary>
	/// <param name="message">The notification, from a generated <c>Create</c> method.</param>
	/// <param name="audience">The audience's key, a constant of the plugin that owns it, for example <c>subscriptions.active</c>.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">The values do not match the type's placeholders, or <paramref name="audience"/> is not a valid key.</exception>
	/// <exception cref="InvalidOperationException">No registered catalog has the message's type, or no <see cref="INotificationAudience"/> has the key.</exception>
	ValueTask BroadcastAsync(NotificationMessage message, string audience, CancellationToken cancellationToken = default);
}
