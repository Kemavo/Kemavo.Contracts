namespace Kemavo.Contracts.Notifications;

/// <summary>A change of a user's inbox, from <see cref="INotificationFeed"/>.</summary>
/// <param name="Kind">What changed.</param>
/// <param name="NotificationIds">
/// The notifications concerned; empty for <see cref="NotificationChangeKind.Read"/> when the user
/// marked everything read.
/// </param>
/// <param name="UnreadCount">The user's unread count right after the change.</param>
public sealed record NotificationChange(NotificationChangeKind Kind, IReadOnlyList<Guid> NotificationIds, int UnreadCount);
