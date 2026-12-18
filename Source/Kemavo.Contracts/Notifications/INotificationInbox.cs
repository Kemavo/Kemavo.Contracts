namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user's in-app notifications (the bell): the list, the unread count and marking them read.
/// The notifications plugin implements it; the UI and other plugins inject it.
/// </summary>
/// <remarks>
/// <para>Only notifications the <see cref="NotificationChannels.Inbox"/> channel was on for are
/// listed. Every user has their own copy of a notification sent to an organization or project, so
/// read state is per user.</para>
/// <para>The caller passes the user whose inbox it is, normally the signed-in user; this contract
/// does no authorization of its own. Ids that are not that user's are ignored.</para>
/// <para>The notifications plugin may delete old notifications (a retention period of its own).</para>
/// </remarks>
public interface INotificationInbox
{
	/// <summary>
	/// A page of the user's notifications, newest first (by <see cref="Notification.OccurredAt"/>,
	/// then by id). Pass the <see cref="Notification.Id"/> of the last item of a page as
	/// <paramref name="before"/> for the next one. An empty page is the end; so is an id that is not
	/// in the list (any more).
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="before">The id of the last item of the previous page; null for the first page.</param>
	/// <param name="take">The size of a page, 1-100.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<IReadOnlyList<Notification>> ListAsync(Guid userId, Guid? before, int take, CancellationToken cancellationToken = default);

	/// <summary>How many of the user's notifications are unread: the number on the bell.</summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<int> UnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Marks the given notifications of the user read. Already read and unknown ids are skipped.
	/// Publishes <see cref="NotificationsReadEvent"/> when anything changed.
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="notificationIds">The notifications to mark.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	ValueTask MarkReadAsync(Guid userId, IReadOnlyCollection<Guid> notificationIds, CancellationToken cancellationToken = default);

	/// <summary>
	/// Marks every notification of the user read. Publishes <see cref="NotificationsReadEvent"/>
	/// with no ids when anything changed.
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	ValueTask MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
