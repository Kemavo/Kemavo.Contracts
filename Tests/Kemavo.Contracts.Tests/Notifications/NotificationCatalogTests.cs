using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications;

public sealed class NotificationCatalogTests
{
	private sealed class Catalog(IReadOnlyList<NotificationGroup> groups, IReadOnlyList<NotificationType> types) : INotificationCatalog
	{
		public IReadOnlyList<NotificationGroup> Groups { get; } = groups;
		public IReadOnlyList<NotificationType> Types { get; } = types;
	}

	private static (NotificationGroup Group, NotificationType Type, Catalog Catalog) Plugin(string groupName, string assembly)
	{
		var group = new NotificationGroup(null, groupName, "Group", declaration: $"{assembly}.Notifications ({assembly})");
		var type = new NotificationType(group, "opened", "Opened", "Opened", "items", declaration: $"{assembly}.Notifications.Opened ({assembly})");
		return (group, type, new Catalog([group], [type]));
	}

	[Fact]
	public void Puts_the_catalogs_together_and_finds_by_key()
	{
		var wallets = Plugin("wallet", "Wallets");
		var observations = Plugin("observation", "Observations");

		var catalog = new NotificationCatalog([wallets.Catalog, observations.Catalog]);

		Assert.Equal([wallets.Group, observations.Group], catalog.Groups);
		Assert.Equal([wallets.Type, observations.Type], catalog.Types);
		Assert.Same(observations.Type, catalog.FindType("observation.opened"));
		Assert.Same(wallets.Group, catalog.FindGroup("wallet"));
		Assert.Null(catalog.FindType("observation"));
		Assert.Null(catalog.FindGroup("missing"));
	}

	[Fact]
	public void The_same_key_in_two_plugins_fails_naming_both_declarations()
	{
		var first = Plugin("observation", "Torodeo.Plugins.Observations");
		var second = Plugin("observation", "Torodeo.Plugins.Watchlists");

		var exception = Assert.Throws<InvalidOperationException>(() => new NotificationCatalog([first.Catalog, second.Catalog]));

		Assert.Contains("'observation'", exception.Message);
		Assert.Contains("Torodeo.Plugins.Observations.Notifications (Torodeo.Plugins.Observations)", exception.Message);
		Assert.Contains("Torodeo.Plugins.Watchlists.Notifications (Torodeo.Plugins.Watchlists)", exception.Message);
	}

	[Fact]
	public void The_same_definition_listed_twice_is_not_a_conflict()
	{
		var plugin = Plugin("observation", "Observations");

		var catalog = new NotificationCatalog([plugin.Catalog, plugin.Catalog]);

		Assert.Single(catalog.Types);
	}
}
