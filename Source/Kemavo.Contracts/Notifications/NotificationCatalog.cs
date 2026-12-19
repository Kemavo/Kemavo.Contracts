namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Every notification group and notification of the application: the generated catalogs of all
/// plugins put together, with a lookup by key. Building it checks that no key is declared twice
/// across plugins (the generator checks one assembly at compile time, but cannot see the others),
/// and throws naming both declarations.
/// </summary>
/// <remarks>
/// <para>The notifications plugin builds it once at startup, so a conflict stops the application
/// before anything is sent:</para>
/// <code>
/// services.AddSingleton(sp => new NotificationCatalog(sp.GetServices&lt;INotificationCatalog&gt;()));
/// // and resolve it while starting (a hosted service, or right after Build()) to fail fast.
/// </code>
/// <para>Do not register this class itself as an <see cref="INotificationCatalog"/>: it is made from them.</para>
/// </remarks>
public sealed class NotificationCatalog : INotificationCatalog
{
	private readonly Dictionary<string, NotificationGroup> _groups = new(StringComparer.Ordinal);
	private readonly Dictionary<string, NotificationType> _types = new(StringComparer.Ordinal);

	/// <summary>Puts <paramref name="catalogs"/> together.</summary>
	/// <param name="catalogs">The registered catalogs, one per assembly.</param>
	/// <exception cref="InvalidOperationException">
	/// Two different groups or notifications have the same key. The message names both declarations
	/// (class and assembly).
	/// </exception>
	public NotificationCatalog(IEnumerable<INotificationCatalog> catalogs)
	{
		ArgumentNullException.ThrowIfNull(catalogs);

		var declared = new Dictionary<string, (object Definition, string Declaration)>(StringComparer.Ordinal);
		var groups = new List<NotificationGroup>();
		var types = new List<NotificationType>();

		foreach (var catalog in catalogs)
		{
			foreach (var group in catalog.Groups)
			{
				if (Add(declared, group.Key, group, group.Declaration))
				{
					groups.Add(group);
					_groups.Add(group.Key, group);
				}
			}

			foreach (var type in catalog.Types)
			{
				if (Add(declared, type.Key, type, type.Declaration))
				{
					types.Add(type);
					_types.Add(type.Key, type);
				}
			}
		}

		Groups = groups;
		Types = types;
	}

	/// <summary>Every group, catalog by catalog, each in its own order (parents before children).</summary>
	public IReadOnlyList<NotificationGroup> Groups { get; }

	/// <summary>Every notification, catalog by catalog, each in its own order.</summary>
	public IReadOnlyList<NotificationType> Types { get; }

	/// <summary>The notification with <paramref name="key"/>, for example the type of a <see cref="NotificationMessage"/>; null when there is none.</summary>
	public NotificationType? FindType(string key) => _types.GetValueOrDefault(key);

	/// <summary>The group with <paramref name="key"/>; null when there is none.</summary>
	public NotificationGroup? FindGroup(string key) => _groups.GetValueOrDefault(key);

	private static bool Add(Dictionary<string, (object Definition, string Declaration)> declared, string key, object definition, string declaration)
	{
		if (!declared.TryGetValue(key, out var first))
		{
			declared.Add(key, (definition, declaration));
			return true;
		}

		if (ReferenceEquals(first.Definition, definition))
			return false;

		throw new InvalidOperationException(
			$"The notification key '{key}' is declared twice: by {first.Declaration} and by {declaration}. " +
			"Keys are unique across all plugins, groups and notifications alike: rename one of them (name each plugin's top-level group after the plugin).");
	}
}
