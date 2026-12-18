namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification's switch for one channel. How to draw it: <see cref="Configurable"/> false and
/// <see cref="Default"/> false: hide it (never sent); <see cref="Configurable"/> false and
/// <see cref="Default"/> true: on and locked (required); <see cref="Configurable"/> true: a switch
/// showing <see cref="Enabled"/>.
/// </summary>
/// <param name="Channel">The channel (one flag).</param>
/// <param name="Default">Whether it is on when the user has made no choice: in <see cref="NotificationType.Channels"/>.</param>
/// <param name="Configurable">Whether the user may change it: in <see cref="NotificationType.Configurable"/>.</param>
/// <param name="Choice">The user's explicit choice on this notification; null when they made none.</param>
/// <param name="Enabled">Whether the user gets it now: <see cref="NotificationRules.IsEnabled"/>.</param>
public sealed record NotificationTypeChannel(NotificationChannels Channel, bool Default, bool Configurable, bool? Choice, bool Enabled);
