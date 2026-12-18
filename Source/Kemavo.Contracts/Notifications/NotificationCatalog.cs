namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A ready-made <see cref="INotificationCatalog"/> over a fixed list of types. Register one per
/// plugin: <c>services.AddSingleton&lt;INotificationCatalog&gt;(new NotificationCatalog(MyNotifications.A, MyNotifications.B));</c>
/// </summary>
public sealed class NotificationCatalog : INotificationCatalog
{
	/// <summary>A catalog of <paramref name="types"/>, in the order given.</summary>
	/// <exception cref="ArgumentNullException">The list or one of its types is null.</exception>
	public NotificationCatalog(params IReadOnlyList<NotificationType> types)
	{
		ArgumentNullException.ThrowIfNull(types);
		foreach (var type in types)
			ArgumentNullException.ThrowIfNull(type, nameof(types));

		Types = [.. types];
		Groups = GroupsOf(Types);
	}

	/// <inheritdoc />
	public IReadOnlyList<NotificationType> Types { get; }

	/// <inheritdoc />
	public IReadOnlyList<NotificationGroup> Groups { get; }

	/// <summary>
	/// Every group the <paramref name="types"/> are in, and every group above those, each once
	/// (compared by key), parents before their children.
	/// </summary>
	public static IReadOnlyList<NotificationGroup> GroupsOf(IEnumerable<NotificationType> types)
	{
		ArgumentNullException.ThrowIfNull(types);

		var groups = new List<NotificationGroup>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var chain = new Stack<NotificationGroup>();

		foreach (var type in types)
		{
			for (var group = type.Group; group is not null && !seen.Contains(group.Key); group = group.Parent)
				chain.Push(group);

			while (chain.TryPop(out var group))
			{
				if (seen.Add(group.Key))
					groups.Add(group);
			}
		}

		return groups;
	}
}
