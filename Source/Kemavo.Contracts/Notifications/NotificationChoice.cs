namespace Kemavo.Contracts.Notifications;

/// <summary>
/// One explicit choice a user made in the notification settings: a channel turned on or off for a
/// group or for a notification. No choice for a key and channel means "as the default".
/// </summary>
/// <param name="Key">The key of a group or of a notification, for example <c>observation.important</c>.</param>
/// <param name="Channel">Exactly one channel.</param>
/// <param name="Enabled">Whether the user wants it.</param>
public sealed record NotificationChoice(string Key, NotificationChannels Channel, bool Enabled);
