namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user's in-app notifications (the bell), for a dashboard: the list, the badge, seen and read.
/// The notifications plugin implements it; the UI and other plugins inject it.
/// </summary>
/// <remarks>
/// <para><b>Seen and read are two things.</b> <i>Seen</i>: the user opened the bell, so the badge
/// count goes to zero (<see cref="UnseenCountAsync"/>, <see cref="MarkSeenAsync"/>). <i>Read</i>:
/// the user clicked one notification, which then stops being highlighted
/// (<see cref="MarkReadAsync"/>, <see cref="MarkAllReadAsync"/>). Reading a notification also makes
/// it seen.</para>
/// <para>Only notifications the <see cref="NotificationChannels.Inbox"/> channel was on for are
/// listed. Every user has their own copy, so seen and read state are per user.</para>
/// <para>The caller passes the user whose inbox it is, normally the signed-in user; this contract
/// does no authorization of its own. Ids that are not that user's are ignored. Expired and
/// withdrawn notifications are not listed. Collapsing several notifications into one item is the
/// notifications plugin's choice.</para>
/// <para><b>Retention.</b> A notification with no lifetime does not expire on its own, but the
/// notifications plugin still deletes old ones, as large services do (GitHub deletes inbox
/// notifications after about five months unless they are saved). A sensible default, configurable:
/// read items go after 90 days, every item after 365 days.</para>
/// </remarks>
public interface INotificationInbox
{
	/// <summary>
	/// A page of the user's notifications, newest first (by <see cref="InboxItem.OccurredAt"/>,
	/// then by id). Pass the <see cref="InboxItem.Id"/> of the last item of a page as
	/// <paramref name="before"/> for the next one. An empty page is the end; so is an id that is not
	/// in the list (any more).
	/// </summary>
	/// <remarks>
	/// A collapsed item moves to the top when another notification joins it, so an id alone is not a
	/// stable position. <paramref name="before"/> names an item; the notifications plugin reads that
	/// item's (<see cref="InboxItem.OccurredAt"/>, <see cref="InboxItem.Id"/>) and returns the items
	/// after it in (<c>OccurredAt</c> descending, <c>Id</c>) order: a keyset page, one indexed query.
	/// An item that moved up while the user was paging is not shown again further down. Items whose
	/// <c>OccurredAt</c> is still in the future (scheduled) are not listed yet.
	/// </remarks>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="before">The id of the last item of the previous page; null for the first page.</param>
	/// <param name="take">The size of a page, 1-100.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<IReadOnlyList<InboxItem>> ListAsync(Guid userId, Guid? before, int take, CancellationToken cancellationToken = default);

	/// <summary>How many of the user's notifications are unseen: the number on the bell.</summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<int> UnseenCountAsync(Guid userId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Marks every notification of the user seen: call it when the user opens the bell. Publishes
	/// <see cref="NotificationsSeenEvent"/> when anything changed.
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	ValueTask MarkSeenAsync(Guid userId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Marks the given notifications of the user read (and seen): call it when the user clicks one.
	/// Already read and unknown ids are skipped. Publishes <see cref="NotificationsReadEvent"/> when
	/// anything changed.
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="notificationIds">The notifications to mark.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	ValueTask MarkReadAsync(Guid userId, IReadOnlyCollection<Guid> notificationIds, CancellationToken cancellationToken = default);

	/// <summary>
	/// Marks every notification of the user read (and seen). Publishes
	/// <see cref="NotificationsReadEvent"/> with no ids when anything changed.
	/// </summary>
	/// <param name="userId">Whose inbox.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	ValueTask MarkAllReadAsync(Guid userId, CancellationToken cancellationToken = default);
}
