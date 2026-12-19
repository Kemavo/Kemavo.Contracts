using System.Text.Json;
using System.Text.Json.Serialization;
using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications;

public sealed class NotificationMessageTests
{
	private static readonly DateTime At = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

	private static NotificationMessage Message(string value = "Gas")
		=> new("observation.important.opened", new Dictionary<string, string> { ["name"] = value }, At);

	[Fact]
	public void The_values_are_a_copy_and_the_time_is_utc()
	{
		var values = new Dictionary<string, string> { ["name"] = "Gas" };
		var local = new DateTime(2026, 12, 19, 11, 0, 0, DateTimeKind.Local);

		var message = new NotificationMessage("t", values, local);
		values["name"] = "changed";
		values["other"] = "added";

		Assert.Equal("Gas", message.Values["name"]);
		Assert.Single(message.Values);
		Assert.Equal(local.ToUniversalTime(), message.OccurredAt);
		Assert.Equal(DateTimeKind.Utc, new NotificationMessage("t", values, DateTime.SpecifyKind(At, DateTimeKind.Unspecified)).OccurredAt.Kind);
	}

	[Fact]
	public void A_value_up_to_256_characters_is_accepted_and_a_longer_one_refused()
	{
		Assert.Equal(NotificationLimits.Value, Message(new string('v', NotificationLimits.Value)).Values["name"].Length);
		Assert.Throws<ArgumentException>(() => Message(new string('v', NotificationLimits.Value + 1)));
	}

	[Fact]
	public void Values_are_plain_strings_and_never_null()
		=> Assert.Throws<ArgumentNullException>(() => new NotificationMessage("t", new Dictionary<string, string> { ["name"] = null! }, At));

	[Fact]
	public void Value_names_are_identifiers()
		=> Assert.Throws<ArgumentException>(() => new NotificationMessage("t", new Dictionary<string, string> { ["na-me"] = "x" }, At));

	[Fact]
	public void The_extra_line_is_at_most_64_characters_and_blank_is_none()
	{
		Assert.Equal("1 reaction", (Message() with { Extra = "1 reaction" }).Extra);
		Assert.Null((Message() with { Extra = " " }).Extra);
		Assert.Throws<ArgumentException>(() => Message() with { Extra = new string('e', NotificationLimits.Extra + 1) });
	}

	[Fact]
	public void It_serializes_with_a_source_generated_context()
	{
		var message = Message("<script>") with
		{
			Image = "https://cdn.example.com/a.png",
			Extra = "1 reaction",
			ActivityId = Guid.NewGuid(),
			ExpiresAt = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc),
		};

		var json = JsonSerializer.Serialize(message, MessageJson.Default.NotificationMessage);
		var back = JsonSerializer.Deserialize(json, MessageJson.Default.NotificationMessage)!;

		Assert.Equal(message.Type, back.Type);
		Assert.Equal(message.Values, back.Values);
		Assert.Equal(message.Image, back.Image);
		Assert.Equal(message.Extra, back.Extra);
		Assert.Equal(message.OccurredAt, back.OccurredAt);
		Assert.Equal(message.ActivityId, back.ActivityId);
		Assert.Equal(message.ExpiresAt, back.ExpiresAt);
	}
}

[JsonSerializable(typeof(NotificationMessage))]
internal sealed partial class MessageJson : JsonSerializerContext;
