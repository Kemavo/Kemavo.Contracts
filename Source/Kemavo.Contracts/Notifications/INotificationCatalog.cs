namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Every notification group and notification one assembly declares. The source generator writes it
/// from the <see cref="NotificationGroupAttribute"/> and <see cref="NotificationAttribute"/>
/// declarations, and the generated <c>services.AddNotifications()</c> registers it in DI as one of
/// many. Nothing is found by reflection, so it works under Native AOT and trimming.
/// </summary>
/// <remarks>
/// <para>The notifications plugin resolves <c>IEnumerable&lt;INotificationCatalog&gt;</c> at startup:
/// it writes the groups and notifications into its database, builds the settings tree from them,
/// and fails to start when two assemblies use the same key (one assembly is checked at compile
/// time). Sending a type that no registered catalog lists throws, so a forgotten
/// <c>AddNotifications()</c> shows up on the first send.</para>
/// <para>The tree is given by <see cref="NotificationGroup.Parent"/> and <see cref="NotificationType.Group"/>.</para>
/// </remarks>
public interface INotificationCatalog
{
	/// <summary>
	/// The groups, parents before their children; siblings by <see cref="NotificationGroup.Order"/>,
	/// then in declaration order.
	/// </summary>
	IReadOnlyList<NotificationGroup> Groups { get; }

	/// <summary>The notifications, group by group in the order of <see cref="Groups"/>, each group's in declaration order.</summary>
	IReadOnlyList<NotificationType> Types { get; }
}
