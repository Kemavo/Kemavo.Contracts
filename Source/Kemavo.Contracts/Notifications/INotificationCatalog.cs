namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The notification types one plugin declares. Every plugin that sends notifications registers one
/// in DI, as one of many (the notifications plugin resolves <c>IEnumerable&lt;INotificationCatalog&gt;</c>).
/// Nothing is found by reflection or scanning, so it works under Native AOT and trimming.
/// </summary>
/// <remarks>
/// <para>The ready-made <see cref="NotificationCatalog"/> is enough for most plugins:</para>
/// <code>
/// services.AddSingleton&lt;INotificationCatalog&gt;(new NotificationCatalog(
///     ObservationNotifications.Opened,
///     ObservationNotifications.Closed));
/// </code>
/// <para>The notifications plugin reads every catalog at startup and fails to start when two
/// groups or types share a key, or a key is used both by a group and by a type. Sending a type that
/// no catalog lists throws, so a forgotten registration shows up on the first send.</para>
/// </remarks>
public interface INotificationCatalog
{
	/// <summary>The plugin's notification types, in the order the settings panel lists them within a group.</summary>
	IReadOnlyList<NotificationType> Types { get; }

	/// <summary>
	/// The plugin's groups. By default every group a type is in, and every group above it, each
	/// once, parents before their children. A group with no types beneath it is not shown anyway,
	/// so there is rarely a reason to implement this.
	/// </summary>
	IReadOnlyList<NotificationGroup> Groups => NotificationCatalog.GroupsOf(Types);
}
