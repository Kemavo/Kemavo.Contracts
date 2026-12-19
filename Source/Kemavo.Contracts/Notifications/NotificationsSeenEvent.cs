namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user opened the bell: all their notifications are seen and the badge count is zero.
/// Published by the notifications plugin after the change was saved, only when something changed,
/// with the same rules as <see cref="NotificationCreatedEvent"/>.
/// </summary>
/// <param name="UserId">The user.</param>
/// <param name="SeenAt">When they were marked seen.</param>
public sealed record NotificationsSeenEvent(Guid UserId, DateTime SeenAt);
