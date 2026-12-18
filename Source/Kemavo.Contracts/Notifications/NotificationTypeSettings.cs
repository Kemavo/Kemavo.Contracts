namespace Kemavo.Contracts.Notifications;

/// <summary>A type in the settings tree: its switches.</summary>
/// <param name="Key">The type's key.</param>
/// <param name="Title">The type's name, a translation key: <see cref="NotificationType.Title"/>, or its template when it has none.</param>
/// <param name="Channels">One switch per channel, in <see cref="NotificationChannel"/> order, always every channel.</param>
public sealed record NotificationTypeSettings(string Key, string Title, IReadOnlyList<NotificationTypeChannel> Channels);
