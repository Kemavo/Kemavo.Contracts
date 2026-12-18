namespace Kemavo.Contracts.Notifications;

/// <summary>A type's switch for one channel.</summary>
/// <param name="Channel">The channel.</param>
/// <param name="Policy">
/// What the developer decided. <see cref="ChannelPolicy.Off"/>: hide the switch.
/// <see cref="ChannelPolicy.Required"/>: show it on and locked. Optional: the user may change it.
/// </param>
/// <param name="Choice">The user's explicit choice on this type; null when they made none.</param>
/// <param name="Enabled">Whether the user gets it now: <see cref="NotificationRules.IsEnabled"/>.</param>
public sealed record NotificationTypeChannel(NotificationChannel Channel, ChannelPolicy Policy, bool? Choice, bool Enabled);
