namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Every notification group and notification one assembly declares. The source generator writes it
/// from the <see cref="NotificationGroupAttribute"/> and <see cref="NotificationAttribute"/>
/// declarations, and the generated <c>services.AddNotifications()</c> registers it in DI as one of
/// many. Nothing is found by reflection, so it works under Native AOT and trimming.
/// </summary>
/// <remarks>
/// The notifications plugin puts all of them together with <see cref="NotificationCatalog"/> at
/// startup, which fails when two assemblies declare the same key, writes the groups and
/// notifications into its database and builds its settings from them. A message whose type no
/// registered catalog has is refused, so a forgotten <c>AddNotifications()</c> shows up on the first send.
/// The tree is given by <see cref="NotificationGroup.Parent"/> and <see cref="NotificationType.Group"/>.
/// The order here is the order of the settings; the bell lists notifications by time.
/// </remarks>
public interface INotificationCatalog
{
	/// <summary>
	/// The groups, parents before their children; siblings by <see cref="NotificationGroup.Order"/>,
	/// then in declaration order.
	/// </summary>
	IReadOnlyList<NotificationGroup> Groups { get; }

	/// <summary>
	/// The notifications, group by group in the order of <see cref="Groups"/>; within a group by
	/// <see cref="NotificationType.Order"/>, then in declaration order.
	/// </summary>
	IReadOnlyList<NotificationType> Types { get; }
}
