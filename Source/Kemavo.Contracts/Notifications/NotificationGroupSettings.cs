namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A group in the settings tree (<see cref="INotificationPreferences.GetAsync"/>): its switches,
/// its nested groups and its notifications.
/// </summary>
/// <param name="Key">The group's key.</param>
/// <param name="Title">The group's name, a translation key.</param>
/// <param name="Description">A sentence under the name, a translation key; null when there is none.</param>
/// <param name="Channels">One switch per channel of <see cref="NotificationRules.KnownChannels"/>, in that order.</param>
/// <param name="Groups">Nested groups, in catalog order.</param>
/// <param name="Types">The notifications directly in this group, in catalog order.</param>
public sealed record NotificationGroupSettings(
	string Key,
	string Title,
	string? Description,
	IReadOnlyList<NotificationGroupChannel> Channels,
	IReadOnlyList<NotificationGroupSettings> Groups,
	IReadOnlyList<NotificationTypeSettings> Types);
