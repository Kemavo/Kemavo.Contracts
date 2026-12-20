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
		Assert.Equal("observation.important.opened", ObservationNotifications.Important.Opened.Definition.Key);
		Assert.Equal("sample.ready", SamplePlugin.Notifications.Ready.Definition.Key);
		Assert.Equal(ObservationNotifications.Important.Key, ObservationNotifications.Important.Group.Key);
	}

	[Fact]
	public void Texts_icon_link_and_the_tree_come_from_the_attributes()
	{
		var opened = ObservationNotifications.Important.Opened.Definition;

		Assert.Equal("Observation opened", opened.Title);
		Assert.Equal("Observation <b>{name}</b> was {state}", opened.Template);
		Assert.Equal("observations/{slug}", opened.Link);
		Assert.Equal("eye", opened.Icon);
		Assert.Equal("When an observation you follow opens", opened.Description);
		Assert.Equal(["name", "state", "slug"], opened.Placeholders);
		Assert.Same(ObservationNotifications.Important.Group, opened.Group);
		Assert.Same(ObservationNotifications.Group, opened.Group.Parent);
		Assert.Equal(
			"Kemavo.Contracts.Tests.Notifications.Sample.ObservationNotifications.Important.Opened (Kemavo.Contracts.Tests)",
			opened.Declaration);
	}

	[Fact]
	public void Three_levels_inherit_with_the_lock_of_the_middle_one()
	{
		Assert.Equal((Inbox | Push, Inbox | Push | Credential), Channels(ObservationNotifications.Group));
		Assert.Equal((Inbox | Push, Inbox | Credential), Channels(ObservationNotifications.Important.Group));
		Assert.Equal((Inbox | Push, Inbox | Credential), Channels(ObservationNotifications.Important.Opened.Definition));
		Assert.Equal((Inbox | Credential, Inbox | Push), Channels(ObservationNotifications.Important.Deleted.Definition));
		Assert.Equal((Inbox | Push, Inbox | Push | Credential), Channels(ObservationNotifications.Commented.Definition));
		Assert.Equal((None, Credential), Channels(ObservationNotifications.Digest.Weekly.Definition));
		Assert.Equal((Inbox | Credential, None), Channels(SecurityNotifications.SignIn.Definition));
		Assert.Equal((Inbox, Inbox), Channels(SamplePlugin.Notifications.Ready.Definition));

		static (NotificationChannels, NotificationChannels) Channels(object definition) => definition switch
		{
			NotificationGroup group => (group.Channels, group.Configurable),
			NotificationType type => (type.Channels, type.Configurable),
			_ => throw new ArgumentException(null, nameof(definition)),
		};
	}

	[Fact]
	public void Lifetimes_are_inherited_overridden_or_turned_off()
	{
		// inherited: not written, the group's 30 days (two levels down too)
		Assert.Equal(TimeSpan.FromDays(30), ObservationNotifications.Commented.Definition.Lifetime);
		Assert.Equal(TimeSpan.FromDays(30), ObservationNotifications.Digest.Weekly.Definition.Lifetime);
		// overridden
		Assert.Equal(TimeSpan.FromDays(7), ObservationNotifications.Liked.Definition.Lifetime);
		Assert.Equal(TimeSpan.FromHours(12), ObservationNotifications.Important.Opened.Definition.Lifetime);
		// Lifetime = null written out: never, on a notification and on a group (for everything beneath)
		Assert.Null(ObservationNotifications.Pinned.Definition.Lifetime);
		Assert.Null(ObservationNotifications.Archive.Group.Lifetime);
		Assert.Null(ObservationNotifications.Archive.Archived.Definition.Lifetime);
		// nothing anywhere: never
		Assert.Null(SamplePlugin.Notifications.Ready.Definition.Lifetime);
	}

	[Fact]
	public void Priorities_are_inherited_level_by_level_and_may_be_overridden()
	{
		// nothing written anywhere: Normal
		Assert.Equal(NotificationPriority.Normal, ObservationNotifications.Group.Priority);
		Assert.Equal(NotificationPriority.Normal, ObservationNotifications.Important.Opened.Definition.Priority);
		// inherited from the group
		Assert.Equal(NotificationPriority.Low, ObservationNotifications.Digest.Weekly.Definition.Priority);
		Assert.Equal(NotificationPriority.Urgent, SecurityNotifications.SignIn.Definition.Priority);
		// overridden on the notification
		Assert.Equal(NotificationPriority.Urgent, ObservationNotifications.Important.Deleted.Definition.Priority);
	}

	[Fact]
	public void A_send_may_override_the_priority_and_the_message_carries_the_result()
	{
		var weekly = new ObservationNotifications.Digest.Weekly(total: "3", @event: "Gas");

		Assert.Null(weekly.Priority);
		Assert.Equal(NotificationPriority.Low, weekly.ToMessage().Priority);
		Assert.Equal(NotificationPriority.Urgent, new ObservationNotifications.Digest.Weekly(total: "3", @event: "Gas") { Priority = NotificationPriority.Urgent }.ToMessage().Priority);
		Assert.Throws<ArgumentOutOfRangeException>(() => new ObservationNotifications.Digest.Weekly(total: "3", @event: "Gas") { Priority = (NotificationPriority)7 });
	}

	[Fact]
	public void A_notification_is_built_with_new_by_position_or_by_name()
	{
		var byPosition = new ObservationNotifications.Important.Opened("Gas", "opened", "gas 1");
		var byName = new ObservationNotifications.Important.Opened(name: "Gas", state: "opened", slug: "gas 1");

		Assert.Same(ObservationNotifications.Important.Opened.Definition, byPosition.Type);
		Assert.Equal(byName.Values, byPosition.Values);
		Assert.Equal(new Dictionary<string, string> { ["name"] = "Gas", ["state"] = "opened", ["slug"] = "gas 1" }, byName.Values);
		Assert.Equal("observations/gas%201", byName.Link);

		var weekly = new ObservationNotifications.Digest.Weekly(total: "3", @event: "Gas");
		Assert.Equal("digests", weekly.Link);
		Assert.Empty(new SamplePlugin.Notifications.Ready().Values);
	}

	[Fact]
	public void Image_extra_and_time_are_init_properties_and_the_message_carries_them()
	{
		var liked = new ObservationNotifications.Liked("Anna", "<script>", "gas-1")
		{
			Image = "https://cdn.example.com/u/anna.png",
			Extra = "1 reaction",
			OccurredAt = new DateTime(2026, 12, 19, 9, 0, 0, DateTimeKind.Utc),
		};

		var message = liked.ToMessage();

		Assert.Equal("observation.liked", message.Type);
		Assert.Equal("<script>", message.Values["observation"]);
		Assert.Equal("https://cdn.example.com/u/anna.png", message.Image.Value);
		Assert.Equal("1 reaction", message.Extra);
		Assert.Equal(liked.OccurredAt, message.OccurredAt);
	}

	[Fact]
	public void The_activity_id_and_the_expiry_travel_in_the_message()
	{
		var likeId = Guid.NewGuid();
		var occurredAt = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
		var endOfSale = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);

		var byDuration = new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { ActivityId = likeId, Expires = TimeSpan.FromDays(3), OccurredAt = occurredAt };
		var byDate = new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { Expires = endOfSale, OccurredAt = occurredAt };
		var none = new ObservationNotifications.Liked("Anna", "Gas", "gas-1");

		Assert.Equal(likeId, byDuration.ToMessage().ActivityId);
		Assert.Equal(occurredAt.AddDays(3), byDuration.ToMessage().ExpiresAt);     // a duration counts from OccurredAt
		Assert.Equal(endOfSale, byDate.ToMessage().ExpiresAt);
		Assert.Null(none.ToMessage().ExpiresAt);       // the definition's lifetime applies
		Assert.Null(none.ActivityId);
		Assert.Null(new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { Expires = default(NotificationExpiry) }.Expires);   // an empty expiry is none
	}

	[Fact]
	public void OccurredAt_is_now_unless_set_and_always_utc()
	{
		var before = DateTime.UtcNow;
		var now = new ObservationNotifications.Liked("Anna", "Gas", "gas-1");
		var after = DateTime.UtcNow;
		var local = new DateTime(2026, 12, 19, 11, 0, 0, DateTimeKind.Local);
		var unspecified = new DateTime(2026, 12, 19, 11, 0, 0, DateTimeKind.Unspecified);

		Assert.InRange(now.OccurredAt, before, after);
		Assert.Equal(DateTimeKind.Utc, now.OccurredAt.Kind);
		Assert.Equal(local.ToUniversalTime(), new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { OccurredAt = local }.OccurredAt);
		Assert.Equal(unspecified.Ticks, new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { OccurredAt = unspecified }.OccurredAt.Ticks);
		Assert.Equal(DateTimeKind.Utc, new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { OccurredAt = unspecified }.ToMessage().OccurredAt.Kind);
	}

	[Fact]
	public void An_expiry_date_more_than_365_days_after_the_time_fails_and_a_past_one_is_kept()
	{
		var occurredAt = new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);
		ObservationNotifications.Liked Liked(DateTime expires) => new("Anna", "Gas", "gas-1") { OccurredAt = occurredAt, Expires = expires };

		Assert.Equal(occurredAt.AddDays(365), Liked(occurredAt.AddDays(365)).ToMessage().ExpiresAt);
		Assert.Throws<ArgumentOutOfRangeException>(() => Liked(occurredAt.AddDays(366)).ToMessage());
		Assert.Equal(occurredAt.AddDays(-1), Liked(occurredAt.AddDays(-1)).ToMessage().ExpiresAt);   // already expired: the plugin drops it
	}

	[Fact]
	public void The_values_are_a_frozen_copy()
	{
		var values = new Dictionary<string, string> { ["name"] = "Anna", ["state"] = "opened", ["slug"] = "gas-1" };
		var opened = new Opened(values);

		values["name"] = "changed";

		Assert.Equal("Anna", opened.Values["name"]);
		Assert.Equal("Anna", opened.ToMessage().Values["name"]);
	}

	/// <summary>A hand-written notification over the generated definition, to pass a dictionary the caller keeps.</summary>
	private sealed class Opened(IReadOnlyDictionary<string, string> values) : Notification(ObservationNotifications.Important.Opened.Definition, values);

	[Fact]
	public void Value_limits_are_checked_in_the_constructor()
	{
		Assert.Throws<ArgumentException>(() => new ObservationNotifications.Liked(new string('a', NotificationLimits.Value + 1), "Gas", "gas-1"));
		Assert.Throws<ArgumentNullException>(() => new ObservationNotifications.Liked(null!, "Gas", "gas-1"));
		Assert.Throws<ArgumentException>(() => new ObservationNotifications.Liked("Anna", "Gas", "gas-1") { Extra = new string('e', NotificationLimits.Extra + 1) });
	}

	[Fact]
	public void A_collapsible_notification_has_its_collapsed_template_and_no_count_or_others_parameter()
	{
		var liked = ObservationNotifications.Liked.Definition;

		Assert.Equal("<b>{name}</b> and {others} others liked {observation} ({count} likes)", liked.Collapsed);
		Assert.Equal(["name", "observation", "slug"], liked.Placeholders);
		Assert.Null(ObservationNotifications.Important.Opened.Definition.Collapsed);
	}

	[Fact]
	public void AddNotifications_registers_the_catalog_once_and_the_audiences_scoped()
	{
		var services = new ServiceCollection();

		services.AddNotifications().AddNotifications();

		Assert.Single(services, d => d.ServiceType == typeof(INotificationCatalog));
		var audience = Assert.Single(services, d => d.ServiceType == typeof(EndingSubscriptions));
		Assert.Equal(ServiceLifetime.Scoped, audience.Lifetime);
		Assert.DoesNotContain(services, d => d.ServiceType == typeof(AudienceBase));
	}

	[Fact]
	public async Task A_registered_audience_runs_from_the_container()
	{
		var services = new ServiceCollection().AddNotifications();
		services.AddSingleton(new FakeSubscriptions(2500));
		await using var provider = services.BuildServiceProvider();
		await using var scope = provider.CreateAsyncScope();
		var sender = new BufferingSender(batchSize: 500);

		await scope.ServiceProvider.GetRequiredService<EndingSubscriptions>().RunAsync(sender, CancellationToken.None);
		await sender.FlushAsync();

		Assert.Equal(2500, sender.Sent.Count);
		Assert.Equal(5, sender.Batches);
		Assert.Equal(3, provider.GetRequiredService<FakeSubscriptions>().Queries);
		Assert.All(sender.Sent, s => Assert.Equal("subscription.ending", s.Notification.Type.Key));
	}

	[Fact]
	public void The_catalog_orders_groups_and_notifications_by_order_then_declaration()
	{
		var catalog = Catalog();

		// Top-level groups in declaration order: Sample/SampleAudiences.cs comes before Sample/SampleNotifications.cs.
		Assert.Equal(["subscription", "observation", "observation.digest", "observation.important", "observation.archive", "security", "sample"], catalog.Groups.Select(g => g.Key));
		Assert.Equal(
			["subscription.ending", "observation.commented", "observation.liked", "observation.pinned", "observation.digest.weekly", "observation.important.deleted", "observation.important.closed", "observation.important.opened", "observation.archive.archived", "security.sign-in", "sample.ready"],
			catalog.Types.Select(t => t.Key));
	}

	[Fact]
	public void The_combined_catalog_finds_a_message_type()
	{
		var combined = new NotificationCatalog([Catalog()]);
		var message = new ObservationNotifications.Important.Closed(name: "Gas", slug: "gas-1").ToMessage();

		Assert.Same(ObservationNotifications.Important.Closed.Definition, combined.FindType(message.Type));
	}

	[Fact]
	public async Task Sending_broadcasting_and_withdrawing()
	{
		var recorder = new Recorder();
		INotifications notifications = recorder;
		var author = Owner.User(Guid.NewGuid());
		var coAuthor = Owner.User(Guid.NewGuid());
		var likeId = Guid.NewGuid();
		var liked = new ObservationNotifications.Liked("Anna", "Gas", "gas-1")
		{
			Image = "https://cdn.example.com/u/anna.png",
			Extra = "1 reaction",
			ActivityId = likeId,
			Expires = TimeSpan.FromDays(3),
			OccurredAt = DateTime.UtcNow,
		};

		await notifications.SendAsync(author, liked);
		await notifications.SendAsync([author, coAuthor], liked);
		await notifications.BroadcastAsync(new SamplePlugin.Notifications.Ready());
		await notifications.BroadcastAsync<EndingSubscriptions>();
		await notifications.WithdrawAsync(likeId);

		Assert.Equal(["send [author]", "send [author, coAuthor]", "broadcast sample.ready", "audience EndingSubscriptions", "withdraw " + likeId],
			recorder.Calls.Select(c => c.Replace(author.ToString(), "author").Replace(coAuthor.ToString(), "coAuthor")));
	}

	private static INotificationCatalog Catalog()
		=> (INotificationCatalog)new ServiceCollection().AddNotifications().First(d => d.ServiceType == typeof(INotificationCatalog)).ImplementationInstance!;

	/// <summary>What the notifications plugin gives an audience: it collects sends and writes them in batches.</summary>
	private sealed class BufferingSender(int batchSize) : INotificationSender
	{
		private readonly List<(IReadOnlyList<Owner> Recipients, Notification Notification)> _buffer = [];

		public List<(IReadOnlyList<Owner> Recipients, Notification Notification)> Sent { get; } = [];

		public int Batches { get; private set; }

		public async ValueTask SendAsync(IReadOnlyList<Owner> recipients, Notification notification, CancellationToken cancellationToken = default)
		{
			_buffer.Add((recipients, notification));
			if (_buffer.Count >= batchSize)
				await FlushAsync();
		}

		public ValueTask FlushAsync()
		{
			if (_buffer.Count > 0)
			{
				Batches++;          // one settings lookup and one insert for the whole batch
				Sent.AddRange(_buffer);
				_buffer.Clear();
			}

			return ValueTask.CompletedTask;
		}
	}

	private sealed class Recorder : INotifications
	{
		public List<string> Calls { get; } = [];

		public ValueTask SendAsync(IReadOnlyList<Owner> recipients, Notification notification, CancellationToken cancellationToken = default)
			=> Record($"send [{string.Join(", ", recipients)}]");

		public ValueTask BroadcastAsync(Notification notification, CancellationToken cancellationToken = default)
			=> Record($"broadcast {notification.Type.Key}");

		public ValueTask BroadcastAsync<TAudience>(CancellationToken cancellationToken = default) where TAudience : NotificationAudience
			=> Record($"audience {typeof(TAudience).Name}");

		public ValueTask WithdrawAsync(Guid activityId, CancellationToken cancellationToken = default)
			=> Record($"withdraw {activityId}");

		private ValueTask Record(string call)
		{
			Calls.Add(call);
			return ValueTask.CompletedTask;
		}
	}
}
