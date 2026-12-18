using Kemavo.Contracts.Notifications;
using Zonit.Extensions;

namespace Kemavo.Contracts.Tests.Notifications;

public sealed class NotificationDefinitionTests
{
	private static class ObservationNotifications
	{
		public static readonly NotificationGroup Observations = new("observations", "Observations");
		public static readonly NotificationGroup Important = new("observations.important", "Important events", Observations, order: 1);

		public static readonly NotificationType Opened = new("observations.opened", Important, "Observation {0} was {1}")
		{
			Title = "Observation opened",
			Push = ChannelPolicy.OptionalOn,
			Email = ChannelPolicy.OptionalOff,
		};

		public static readonly NotificationType Commented = new("observations.commented", Observations, "{0} commented on {1}");
	}

	private static class DeclaredInTheWrongOrder
	{
		public static readonly NotificationType Opened = new("late.opened", Group!, "Opened");
		public static readonly NotificationGroup Group = new("late", "Late");
	}

	[Fact]
	public void Channels_default_to_the_inbox_only()
	{
		var type = ObservationNotifications.Commented;

		Assert.Equal(ChannelPolicy.OptionalOn, type.Inbox);
		Assert.Equal(ChannelPolicy.Off, type.Push);
		Assert.Equal(ChannelPolicy.Off, type.Email);
		Assert.Null(type.Title);
	}

	[Fact]
	public void Policy_reads_the_property_of_the_channel()
	{
		var type = ObservationNotifications.Opened;

		Assert.Equal(ChannelPolicy.OptionalOn, type.Policy(NotificationChannel.Inbox));
		Assert.Equal(ChannelPolicy.OptionalOn, type.Policy(NotificationChannel.Push));
		Assert.Equal(ChannelPolicy.OptionalOff, type.Policy(NotificationChannel.Email));
	}

	[Fact]
	public void A_group_declared_below_its_type_fails_with_a_message_that_says_so()
	{
		var exception = Assert.Throws<TypeInitializationException>(() => DeclaredInTheWrongOrder.Opened);

		var inner = Assert.IsType<ArgumentNullException>(exception.InnerException);
		Assert.Contains("Declare the group", inner.Message);
	}

	[Theory]
	[InlineData("")]
	[InlineData("Observations")]
	[InlineData("observations opened")]
	[InlineData(".observations")]
	[InlineData("observations.")]
	[InlineData("obserwacje.otwarcie-ł")]
	public void Invalid_keys_are_refused(string key)
	{
		Assert.ThrowsAny<ArgumentException>(() => new NotificationGroup(key, "Title"));
		Assert.ThrowsAny<ArgumentException>(() => new NotificationType(key, ObservationNotifications.Observations, "Template"));
	}

	[Theory]
	[InlineData("a")]
	[InlineData("observations")]
	[InlineData("observations.opened")]
	[InlineData("wallets.top-up_done.2")]
	public void Valid_keys_are_accepted(string key)
		=> Assert.Equal(key, new NotificationGroup(key, "Title").Key);

	[Fact]
	public void A_key_longer_than_128_characters_is_refused()
	{
		Assert.Equal(128, new NotificationGroup(new string('a', 128), "Title").Key.Length);
		Assert.Throws<ArgumentException>(() => new NotificationGroup(new string('a', 129), "Title"));
	}

	[Fact]
	public void Title_and_template_are_required()
	{
		Assert.ThrowsAny<ArgumentException>(() => new NotificationGroup("observations", " "));
		Assert.ThrowsAny<ArgumentException>(() => new NotificationType("observations.opened", ObservationNotifications.Observations, ""));
	}

	[Fact]
	public void A_catalog_lists_every_group_once_parents_first()
	{
		var catalog = new NotificationCatalog(ObservationNotifications.Opened, ObservationNotifications.Commented);

		Assert.Equal([ObservationNotifications.Opened, ObservationNotifications.Commented], catalog.Types);
		Assert.Equal(["observations", "observations.important"], catalog.Groups.Select(g => g.Key));
	}

	[Fact]
	public void The_default_groups_of_a_custom_catalog_come_from_its_types()
	{
		INotificationCatalog catalog = new CustomCatalog();

		Assert.Equal(["observations", "observations.important"], catalog.Groups.Select(g => g.Key));
	}

	[Fact]
	public async Task The_short_send_forwards_to_the_request_overload()
	{
		var recorder = new Recorder();
		INotifications notifications = recorder;
		var owner = Owner.User(Guid.NewGuid());

		await notifications.SendAsync(ObservationNotifications.Opened, owner, "Gas", "opened");
		await notifications.SendAsync(ObservationNotifications.Commented, owner);
		await notifications.SendAsync(new NotificationRequest(ObservationNotifications.Opened, owner, ["Gas", "opened"])
		{
			Link = "observations/42",
			Subject = "observation:42",
		});

		Assert.Equal(3, recorder.Requests.Count);
		Assert.Equal(new NotificationRequest(ObservationNotifications.Opened, owner, recorder.Requests[0].Arguments), recorder.Requests[0]);
		Assert.Equal(["Gas", "opened"], recorder.Requests[0].Arguments);
		Assert.Empty(recorder.Requests[1].Arguments);
		Assert.Equal("observations/42", recorder.Requests[2].Link.Value);
		Assert.Equal("observation:42", recorder.Requests[2].Subject);
		Assert.Null(recorder.Requests[2].OccurredAt);
	}

	private sealed class CustomCatalog : INotificationCatalog
	{
		public IReadOnlyList<NotificationType> Types => [ObservationNotifications.Opened];
	}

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
