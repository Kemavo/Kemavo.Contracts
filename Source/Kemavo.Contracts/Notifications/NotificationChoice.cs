namespace Kemavo.Contracts.Notifications;

/// <summary>
/// One explicit choice a user made in the notification settings: a channel turned on or off for a
/// group or for a type. No choice for a key and channel means "as the type's default".
/// </summary>
/// <param name="Key">The key of a <see cref="NotificationGroup"/> or of a <see cref="NotificationType"/>.</param>
/// <param name="Channel">The channel the choice is about.</param>
/// <param name="Enabled">Whether the user wants it.</param>
public sealed record NotificationChoice(string Key, NotificationChannel Channel, bool Enabled);
