namespace Kemavo.Contracts.Notifications;

/// <summary>A change of a user's inbox, from <see cref="INotificationFeed"/>.</summary>
/// <param name="Kind">What changed.</param>
/// <param name="NotificationIds">
/// The inbox items concerned (<see cref="InboxItem.Id"/>): the new or changed ones for
/// <see cref="NotificationChangeKind.Created"/>, those marked for <see cref="NotificationChangeKind.Read"/>,
/// those gone for <see cref="NotificationChangeKind.Removed"/>; empty when the change was about all of
/// them (<see cref="NotificationChangeKind.Seen"/>, or everything marked read).
/// </param>
/// <param name="UnseenCount">The user's unseen count right after the change: the number for the bell.</param>
public sealed record NotificationChange(NotificationChangeKind Kind, IReadOnlyList<Guid> NotificationIds, int UnseenCount);
