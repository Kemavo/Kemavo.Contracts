using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Sends notifications to recipients: the part of <see cref="INotifications"/> an
/// <see cref="NotificationAudience"/> gets to send with.
/// </summary>
/// <remarks>
/// The sender an audience gets from the notifications plugin buffers: it collects the sends and
/// writes them in batches (settings looked up for many users at once, one insert for many copies),
/// so an audience may call it once per user without one database round trip per call. Each call
/// may return before anything is written; the batch is written when it is full and when the
/// audience finishes.
/// </remarks>
public interface INotificationSender
{
	/// <summary>Sends <paramref name="notification"/> to one recipient. Returns once it is accepted; delivery follows in the background.</summary>
	/// <param name="recipient">A user, or an organization or a project (its members).</param>
	/// <param name="notification">The notification, built with <c>new</c>.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">The recipient is <see cref="Owner.Empty"/>.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> has the notification's type.</exception>
	ValueTask SendAsync(Owner recipient, Notification notification, CancellationToken cancellationToken = default)
		=> SendAsync([recipient], notification, cancellationToken);

	/// <summary>Sends <paramref name="notification"/> to several recipients; a user reached more than once gets it once.</summary>
	/// <param name="recipients">Users, organizations and projects; at least one.</param>
	/// <param name="notification">The notification, built with <c>new</c>.</param>
	/// <param name="cancellationToken">Cancels the send before it is accepted.</param>
	/// <exception cref="ArgumentException">There is no recipient, or one is <see cref="Owner.Empty"/>.</exception>
	/// <exception cref="InvalidOperationException">No registered <see cref="INotificationCatalog"/> has the notification's type.</exception>
	ValueTask SendAsync(IReadOnlyList<Owner> recipients, Notification notification, CancellationToken cancellationToken = default);
}
