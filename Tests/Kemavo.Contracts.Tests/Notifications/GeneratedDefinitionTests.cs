using Kemavo.Contracts.Notifications;
using Kemavo.Contracts.Tests.Notifications.Sample;
using Microsoft.Extensions.DependencyInjection;
using Owner = Zonit.Extensions.Owner;
using static Kemavo.Contracts.Notifications.NotificationChannels;

namespace Kemavo.Contracts.Tests.Notifications;

/// <summary>The declarations in Sample/ went through the real generator when this project compiled.</summary>
public sealed class GeneratedDefinitionTests
{
	[Fact]
	public void Keys_join_the_names_of_every_level()
	{
		Assert.Equal("observation", ObservationNotifications.Group.Key);
		Assert.Equal("observation.important", ObservationNotifications.Important.Group.Key);
		Assert.Equal("observation.important.opened", ObservationNotifications.Important.Opened.Key);
		Assert.Equal("observation.commented", ObservationNotifications.Commented.Key);
		Assert.Equal("sample.ready", SamplePlugin.Notifications.Ready.Key);
	}

	[Fact]
	public void Texts_and_the_tree_come_from_the_attributes()
	{
		var opened = ObservationNotifications.Important.Opened;

		Assert.Equal("opened", opened.Name);
		Assert.Equal("Observation opened", opened.Title);
		Assert.Equal("Observation {0} was {1}", opened.Template);
		Assert.Equal("When an observation you follow opens", opened.Description);
		Assert.Same(ObservationNotifications.Important.Group, opened.Group);
		Assert.Same(ObservationNotifications.Group, opened.Group.Parent);
		Assert.Null(ObservationNotifications.Group.Parent);
		Assert.Null(SamplePlugin.Notifications.Group.Parent);
		Assert.Equal("Market observations you follow", ObservationNotifications.Group.Description);
		Assert.Null(ObservationNotifications.Commented.Description);
		Assert.Same(opened, ObservationNotifications.Important.Opened);
	}

	[Fact]
	public void Channels_are_inherited_overridden_and_locked()
	{
		Assert.Equal((Inbox | Push, Inbox | Push | Credential), Channels(ObservationNotifications.Important.Opened));
		Assert.Equal((Inbox | Push, Inbox | Credential), Channels(ObservationNotifications.Important.Closed));
		Assert.Equal((Inbox | Push | Credential, Inbox | Push), Channels(ObservationNotifications.Important.Deleted));
		Assert.Equal((None, Credential), Channels(ObservationNotifications.Digest.Weekly));
		Assert.Equal((Inbox | Credential, None), Channels(SecurityNotifications.SignIn));
		Assert.Equal((Inbox, Inbox), Channels(SamplePlugin.Notifications.Ready));

		static (NotificationChannels, NotificationChannels) Channels(NotificationType type) => (type.Channels, type.Configurable);
	}

	[Fact]
	public void The_lock_keeps_push_on_where_the_group_lets_users_change_it()
	{
		NotificationChoice[] pushOffForTheGroup = [new("observation", Push, false)];

		Assert.False(NotificationRules.IsEnabled(ObservationNotifications.Important.Opened, Push, pushOffForTheGroup));
		Assert.True(NotificationRules.IsEnabled(ObservationNotifications.Important.Closed, Push, pushOffForTheGroup));
		Assert.True(NotificationRules.IsEnabled(ObservationNotifications.Important.Deleted, Credential, [new("observation.important.deleted", Credential, false)]));
	}

	[Fact]
	public void AddNotifications_registers_the_assembly_catalog_once()
	{
		var services = new ServiceCollection();

		services.AddNotifications().AddNotifications();

		var descriptor = Assert.Single(services);
		Assert.Equal(typeof(INotificationCatalog), descriptor.ServiceType);
		Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
		Assert.IsAssignableFrom<INotificationCatalog>(descriptor.ImplementationInstance);
	}

	[Fact]
	public void The_catalog_lists_groups_parents_first_by_order_then_declaration()
	{
		var catalog = Catalog();

		Assert.Equal(
			["observation", "observation.digest", "observation.important", "security", "sample"],
			catalog.Groups.Select(g => g.Key));
		Assert.Equal(
			["observation.commented", "observation.digest.weekly", "observation.important.opened", "observation.important.closed", "observation.important.deleted", "security.sign-in", "sample.ready"],
			catalog.Types.Select(t => t.Key));
		Assert.Same(ObservationNotifications.Important.Opened, catalog.Types[2]);
	}

	[Fact]
	public async Task Sending_takes_one_line_one_or_several_recipients_or_a_request()
	{
		var recorder = new Recorder();
		INotifications notifications = recorder;
		var me = Owner.User(Guid.NewGuid());
		var colleague = Owner.User(Guid.NewGuid());

		await notifications.SendAsync(ObservationNotifications.Important.Opened, me, "Gas", "opened");
		await notifications.SendAsync(ObservationNotifications.Important.Opened, [me, colleague], "Gas", "opened");
		await notifications.SendAsync(ObservationNotifications.Commented, me);
		await notifications.SendAsync(new NotificationRequest(ObservationNotifications.Important.Opened, [me, Owner.Organization(Guid.NewGuid())], ["Gas", "opened"])
		{
			Link = "observations/42",
			Image = "https://cdn.example.com/observations/42.png",
			Subject = "observation:42",
		});

		Assert.Equal([me], recorder.Requests[0].Recipients);
		Assert.Equal(["Gas", "opened"], recorder.Requests[0].Arguments);
		Assert.Equal([me, colleague], recorder.Requests[1].Recipients);
		Assert.Empty(recorder.Requests[2].Arguments);
		Assert.Equal("observations/42", recorder.Requests[3].Link.Value);
		Assert.Equal("https://cdn.example.com/observations/42.png", recorder.Requests[3].Image.Value);
		Assert.Equal("observation:42", recorder.Requests[3].Subject);
		Assert.Null(recorder.Requests[3].OccurredAt);
	}

	private static INotificationCatalog Catalog()
		=> (INotificationCatalog)new ServiceCollection().AddNotifications().Single().ImplementationInstance!;

	private sealed class Recorder : INotifications
	{
		public List<NotificationRequest> Requests { get; } = [];

		public ValueTask SendAsync(NotificationRequest request, CancellationToken cancellationToken = default)
		{
			Requests.Add(request);
			return ValueTask.CompletedTask;
		}
	}
}
