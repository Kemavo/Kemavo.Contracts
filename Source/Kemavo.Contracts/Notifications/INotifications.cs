using System.Diagnostics.CodeAnalysis;
using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Sends and withdraws notifications: a plugin says that something happened, and the notifications
/// plugin does the rest. The notifications plugin implements it; every other plugin injects it.
/// </summary>
/// <remarks>
/// <para>The methods take only whom to and what; everything optional is an init property of the
/// notification (<see cref="Notification.Image"/>, <see cref="Notification.Extra"/>,
/// <see cref="Notification.ActivityId"/>, <see cref="Notification.Expires"/>,
/// <see cref="Notification.OccurredAt"/>).</para>
/// <code>
/// await notifications.SendAsync(author, new ObservationNotifications.Liked(name: "Anna", observation: "Gas", slug: "gas-1") { ActivityId = like.Id });
/// await notifications.SendAsync([author, coAuthor, project], liked);              // several
/// await notifications.BroadcastAsync(new SystemNotifications.Maintenance(at: "02:00"));   // every user
/// await notifications.BroadcastAsync&lt;EndingSubscriptions&gt;();                   // an audience
/// await notifications.WithdrawAsync(like.Id);                                     // Anna unliked
/// </code>
/// <para><b>Everything after the send belongs to the notifications plugin:</b> expanding an
/// organization or a project into its members, sending each user one copy even when they are
/// reached twice, skipping a user who already has the same <see cref="Notification.ActivityId"/>,
/// applying their settings, collapsing, the push and the message to their contact credential in
/// their language, rate limits and costs, storage, expiry, seen and read state.</para>
/// <para><b>Everyone is a separate method.</b> <see cref="Owner"/> is a struct whose default is
/// <see cref="Owner.Empty"/>; if an empty owner meant "everyone", one forgotten assignment would become
/// a mass send. So an empty owner is an error, and only <see cref="BroadcastAsync(Notification, CancellationToken)"/>
/// reaches every user. Its copies have <see cref="InboxItem.Recipient"/> = <see cref="Owner.Empty"/>.</para>
/// <para><b>Personal data.</b> Values are shown to the recipients and stored, so they may contain a
/// name. They never travel in the events, and the notifications plugin erases them with the account.</para>
/// </remarks>
public interface INotifications : INotificationSender
{
	/// <summary>
	/// Sends <paramref name="notification"/> to every user, each on the channels their settings allow.
	/// For announcements to all, such as planned maintenance. Returns once it is accepted; the plugin
	/// reaches the users in the background, in batches.
	/// </summary>
	/// <param name="notification">The notification, built with <c>new</c>.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> has the notification's type.</exception>
	ValueTask BroadcastAsync(Notification notification, CancellationToken cancellationToken = default);

	/// <summary>
	/// Runs the audience <typeparamref name="TAudience"/> in the background: it picks the users and
	/// sends each one their notification. Returns at once.
	/// </summary>
	/// <typeparam name="TAudience">The audience, registered by its assembly's <c>AddNotifications()</c>.</typeparam>
	/// <param name="cancellationToken">Cancels the start, not the run (the run stops with the application).</param>
	/// <exception cref="InvalidOperationException"><typeparamref name="TAudience"/> is not registered.</exception>
	ValueTask BroadcastAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TAudience>(CancellationToken cancellationToken = default)
		where TAudience : NotificationAudience;

	/// <summary>
	/// Withdraws every notification sent with <paramref name="activityId"/> as its
	/// <see cref="Notification.ActivityId"/>, from every recipient: when Anna unlikes, withdraw the like's
	/// id. Fire and forget: returns once accepted; an id nothing was sent with is not an error.
	/// </summary>
	/// <remarks>
	/// <para>A collapsed item ("Anna and 3 others liked…") counts one fewer, or goes when it stood for
	/// one. The notifications plugin also clears it from the users' devices: a silent push or the app's
	/// next sync makes the app delete the delivered notification (iOS
	/// <c>removeDeliveredNotifications</c>, Android <c>NotificationManager.cancel</c>), and a push not yet
	/// delivered is stopped by the push service's expiry (APNs, FCM TTL).</para>
	/// <para>Withdraw what no longer makes sense: the cause is gone (a deleted comment) or undone (an
	/// unlike). Do not withdraw security or billing notifications: they record what happened. A
	/// notification sent without an activity id cannot be withdrawn.</para>
	/// </remarks>
	/// <param name="activityId">The id the notifications were sent with.</param>
	/// <param name="cancellationToken">Cancels the request before it is accepted.</param>
	ValueTask WithdrawAsync(Guid activityId, CancellationToken cancellationToken = default);
}
