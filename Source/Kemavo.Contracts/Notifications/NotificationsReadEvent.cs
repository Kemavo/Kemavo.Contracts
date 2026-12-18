namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user marked notifications read. Published by the notifications plugin after the change was
/// saved, only when something changed, with the same rules as <see cref="NotificationCreatedEvent"/>.
/// </summary>
/// <param name="UserId">The user.</param>
/// <param name="NotificationIds">
/// The notifications that became read. Empty when the user marked everything read
/// (<see cref="INotificationInbox.MarkAllReadAsync"/>).
/// </param>
/// <param name="ReadAt">When they were marked read.</param>
public sealed record NotificationsReadEvent(Guid UserId, IReadOnlyList<Guid> NotificationIds, DateTime ReadAt);
