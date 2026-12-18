namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A group in the settings tree (<see cref="INotificationPreferences.GetAsync"/>): its switches,
/// its nested groups and its types.
/// </summary>
/// <param name="Key">The group's key.</param>
/// <param name="Title">The group's name, a translation key.</param>
/// <param name="Channels">One switch per channel, in <see cref="NotificationChannel"/> order, always every channel.</param>
/// <param name="Groups">Nested groups, ordered.</param>
/// <param name="Types">The types directly in this group, in catalog order.</param>
public sealed record NotificationGroupSettings(
	string Key,
	string Title,
	IReadOnlyList<NotificationGroupChannel> Channels,
	IReadOnlyList<NotificationGroupSettings> Groups,
	IReadOnlyList<NotificationTypeSettings> Types);
