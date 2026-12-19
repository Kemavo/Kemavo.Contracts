using Kemavo.Contracts.Notifications;
using Kemavo.Contracts.Tests.Notifications.Sample;
using Microsoft.Extensions.DependencyInjection;
using static Kemavo.Contracts.Notifications.NotificationChannels;
using Owner = Zonit.Extensions.Owner;

namespace Kemavo.Contracts.Tests.Notifications;

/// <summary>The declarations in Sample/ went through the real generator when this project compiled.</summary>
public sealed class GeneratedDefinitionTests
{
	[Fact]
	public void Keys_join_the_names_of_every_level_and_are_constants()
	{
		Assert.Equal("observation", ObservationNotifications.Key);
		Assert.Equal("observation.important", ObservationNotifications.Important.Key);
		Assert.Equal("observation.important.opened", ObservationNotifications.Important.Opened.Key);
		Assert.Equal("observation.important.opened", ObservationNotifications.Important.Opened.Type.Key);
		Assert.Equal("sample.ready", SamplePlugin.Notifications.Ready.Type.Key);
		Assert.Equal(ObservationNotifications.Important.Key, ObservationNotifications.Important.Group.Key);
	}

	[Fact]
	public void Texts_icon_link_and_the_tree_come_from_the_attributes()
	{
		var opened = ObservationNotifications.Important.Opened.Type;

		Assert.Equal("Observation opened", opened.Title);
		Assert.Equal("Observation <b>{name}</b> was {state}", opened.Template);
		Assert.Equal("observations/{slug}", opened.Link);
		Assert.Equal("eye", opened.Icon);
		Assert.Equal("When an observation you follow opens", opened.Description);
		Assert.Equal(["name", "state", "slug"], opened.Placeholders);
		Assert.Same(ObservationNotifications.Important.Group, opened.Group);
		Assert.Same(ObservationNotifications.Group, opened.Group.Parent);
		Assert.Null(SamplePlugin.Notifications.Group.Parent);
		Assert.Null(ObservationNotifications.Important.Closed.Type.Description);
		Assert.Equal(
			"Kemavo.Contracts.Tests.Notifications.Sample.ObservationNotifications.Important.Opened (Kemavo.Contracts.Tests)",
			opened.Declaration);
	}

	[Fact]
	public void Three_levels_inherit_with_the_lock_of_the_middle_one()
	{
		Assert.Equal((Inbox | Push, Inbox | Push | Credential), Channels(ObservationNotifications.Group));
		Assert.Equal((Inbox | Push, Inbox | Credential), Channels(ObservationNotifications.Important.Group));
		Assert.Equal((Inbox | Push, Inbox | Credential), Channels(ObservationNotifications.Important.Opened.Type));
		Assert.Equal((Inbox | Credential, Inbox | Push), Channels(ObservationNotifications.Important.Deleted.Type));
		Assert.Equal((Inbox | Push, Inbox | Push | Credential), Channels(ObservationNotifications.Commented.Type));
		Assert.Equal((None, Credential), Channels(ObservationNotifications.Digest.Weekly.Type));
		Assert.Equal((Inbox | Credential, None), Channels(SecurityNotifications.SignIn.Type));
		Assert.Equal((Inbox, Inbox), Channels(SamplePlugin.Notifications.Ready.Type));

		static (NotificationChannels, NotificationChannels) Channels(object definition) => definition switch
		{
			NotificationGroup group => (group.Channels, group.Configurable),
			NotificationType type => (type.Channels, type.Configurable),
			_ => throw new ArgumentException(null, nameof(definition)),
		};
	}

	[Fact]
	public void Create_takes_one_named_value_per_placeholder()
	{
		var message = ObservationNotifications.Important.Opened.Create(name: "Gas", state: "opened", slug: "gas-1");

		Assert.Equal("observation.important.opened", message.Type);
		Assert.Equal(new Dictionary<string, string> { ["name"] = "Gas", ["state"] = "opened", ["slug"] = "gas-1" }, message.Values);

		var commented = ObservationNotifications.Commented.Create(author: "Anna", observation: "Gas", excerpt: "<script>", slug: "gas-1", commentId: "42");
		Assert.Equal("<script>", commented.Values["excerpt"]);

		var weekly = ObservationNotifications.Digest.Weekly.Create(count: "3", @event: "Gas");
		Assert.Equal(["count", "event"], weekly.Values.Keys.Order(StringComparer.Ordinal));

		Assert.Empty(SamplePlugin.Notifications.Ready.Create().Values);
	}

	[Fact]
	public void A_collapsible_notification_carries_its_collapsed_template_and_no_others_parameter()
	{
		var liked = ObservationNotifications.Liked.Type;

		Assert.Equal("<b>{name}</b> and {others} others liked {observation}", liked.Collapsed);
		Assert.Equal(["name", "observation", "slug"], liked.Placeholders);
		Assert.Null(ObservationNotifications.Important.Opened.Type.Collapsed);

		var message = ObservationNotifications.Liked.Create(name: "Anna", observation: "Gas", slug: "gas-1");
		Assert.DoesNotContain(NotificationType.OthersPlaceholder, message.Values.Keys);
	}

	[Fact]
	public void AddNotifications_registers_the_assembly_catalog_once()
	{
		var services = new ServiceCollection();

		services.AddNotifications().AddNotifications();

		var descriptor = Assert.Single(services);
		Assert.Equal(typeof(INotificationCatalog), descriptor.ServiceType);
		Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
	}

	[Fact]
	public void The_catalog_orders_groups_and_notifications_by_order_then_declaration()
	{
		var catalog = Catalog();

		Assert.Equal(["observation", "observation.digest", "observation.important", "security", "sample"], catalog.Groups.Select(g => g.Key));
		Assert.Equal(
			["observation.commented", "observation.liked", "observation.digest.weekly", "observation.important.deleted", "observation.important.closed", "observation.important.opened", "security.sign-in", "sample.ready"],
			catalog.Types.Select(t => t.Key));
		Assert.Same(ObservationNotifications.Important.Opened.Type, catalog.Types[5]);
	}

	[Fact]
	public void The_combined_catalog_finds_a_message_type()
	{
		var combined = new NotificationCatalog([Catalog()]);
		var message = ObservationNotifications.Important.Closed.Create(name: "Gas", slug: "gas-1");

		Assert.Same(ObservationNotifications.Important.Closed.Type, combined.FindType(message.Type));
	}

	[Fact]
	public async Task Sending_to_one_several_or_everyone()
	{
		var recorder = new Recorder();
		INotifications notifications = recorder;
		var me = Owner.User(Guid.NewGuid());
		var colleague = Owner.User(Guid.NewGuid());
		var opened = ObservationNotifications.Important.Opened.Create(name: "Gas", state: "opened", slug: "gas-1");

		await notifications.SendAsync(opened, me);
		await notifications.SendAsync(opened with { Image = "https://cdn.example.com/u/anna.png", Extra = "1 reaction" }, [me, colleague]);
		await notifications.BroadcastAsync(SamplePlugin.Notifications.Ready.Create());
		await notifications.BroadcastAsync(SamplePlugin.Notifications.Ready.Create(), "subscriptions.active");

		Assert.Equal([me], recorder.Sends[0].Recipients);
		Assert.Equal([me, colleague], recorder.Sends[1].Recipients);
		Assert.Equal("1 reaction", recorder.Sends[1].Message.Extra);
		Assert.Equal("https://cdn.example.com/u/anna.png", recorder.Sends[1].Message.Image.Value);
		Assert.Null(recorder.Sends[2].Recipients);
		Assert.Null(recorder.Sends[2].Audience);
		Assert.Equal("subscriptions.active", recorder.Sends[3].Audience);
	}

	private static INotificationCatalog Catalog()
		=> (INotificationCatalog)new ServiceCollection().AddNotifications().Single().ImplementationInstance!;

	private sealed class Recorder : INotifications
	{
		public List<(NotificationMessage Message, IReadOnlyList<Owner>? Recipients, string? Audience)> Sends { get; } = [];

		public ValueTask SendAsync(NotificationMessage message, IReadOnlyList<Owner> recipients, CancellationToken cancellationToken = default)
		{
			Sends.Add((message, recipients, null));
			return ValueTask.CompletedTask;
		}

		public ValueTask BroadcastAsync(NotificationMessage message, CancellationToken cancellationToken = default)
		{
			Sends.Add((message, null, null));
			return ValueTask.CompletedTask;
		}

		public ValueTask BroadcastAsync(NotificationMessage message, string audience, CancellationToken cancellationToken = default)
		{
			Sends.Add((message, null, audience));
			return ValueTask.CompletedTask;
		}
	}
}
