using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications.Sample;

// Declarations as a plugin writes them; the generator in Kemavo.Contracts.Generators completes them.

// Grandparent: push on and changeable everywhere beneath, e-mail changeable but off; notifications last 30 days.
[NotificationGroup("observation", "Observations", Description = "Market observations you follow", Lifetime = "30d",
	Channels = NotificationChannels.Inbox | NotificationChannels.Push,
	Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
	[Notification("commented", "New comment", Icon = "comment",
		Template = "<b>{author}</b> commented on {observation}: {excerpt}",
		Link = "observations/{slug}#comment-{commentId}")]
	public sealed partial class Commented;

	// Collapsible: "Anna and 3 others liked Gas". Lasts a week, not the group's 30 days.
	[Notification("liked", "Observation liked", Icon = "like", Lifetime = "7d",
		Template = "<b>{name}</b> liked {observation}",
		Collapsed = "<b>{name}</b> and {others} others liked {observation} ({count} likes)",
		Link = "observations/{slug}")]
	public sealed partial class Liked;

	// Explicitly never expires, although the group's notifications last 30 days.
	[Notification("pinned", "Observation pinned", Lifetime = null, Template = "<b>{name}</b> pinned {observation}", Link = "observations/{slug}")]
	public sealed partial class Pinned;

	// A nested group that turns the inherited lifetime off for everything beneath it.
	[NotificationGroup("archive", "Archive", Order = 2, Lifetime = null)]
	public static partial class Archive
	{
		[Notification("archived", "Observation archived", Template = "<b>{name}</b> was archived", Link = "observations/{slug}")]
		public sealed partial class Archived;
	}

	// Parent: locks push for everything beneath it; its notifications last 12 hours.
	[NotificationGroup("important", "Important events", Order = 1, Locked = NotificationChannels.Push, Lifetime = "12h")]
	public static partial class Important
	{
		// Order 2: listed after Closed although declared first.
		[Notification("opened", "Observation opened", Icon = "eye", Order = 2, Description = "When an observation you follow opens",
			Template = "Observation <b>{name}</b> was {state}", Link = "observations/{slug}")]
		public sealed partial class Opened;

		[Notification("closed", "Observation closed", Icon = "lock", Order = 1,
			Template = "Observation <b>{name}</b> was closed", Link = "observations/{slug}")]
		public sealed partial class Closed;

		// Override: allows push again here, makes the e-mail required, and is urgent.
		[Notification("deleted", "Observation deleted", Priority = NotificationPriority.Urgent,
			Channels = NotificationChannels.Inbox | NotificationChannels.Credential,
			Configurable = NotificationChannels.Inbox | NotificationChannels.Push,
			Template = "Observation <b>{name}</b> was deleted", Link = "observations")]
		public sealed partial class Deleted;
	}

	// Order 0: listed before Important although declared after it.
	[NotificationGroup("digest", "Digests", Priority = NotificationPriority.Low)]
	public static partial class Digest
	{
		// Nothing on by default; only an e-mail the user may turn on. A keyword as a placeholder.
		[Notification("weekly", "Weekly digest", Channels = NotificationChannels.None, Configurable = NotificationChannels.Credential,
			Template = "Your week: {total} observations, {event} first {{beta}}", Link = "digests")]
		public sealed partial class Weekly;
	}
}

// Nothing configurable: everything required.
[NotificationGroup("security", "Security", Priority = NotificationPriority.Urgent,
	Channels = NotificationChannels.Inbox | NotificationChannels.Credential, Configurable = NotificationChannels.None)]
internal static partial class SecurityNotifications
{
	[Notification("sign-in", "New sign-in", Icon = "shield", Template = "New sign-in from {device}", Link = "account/sessions")]
	internal sealed partial class SignIn;
}

// A group nested in a plain class is a top-level group.
public static partial class SamplePlugin
{
	[NotificationGroup("sample", "Sample plugin")]
	public static partial class Notifications
	{
		[Notification("ready", "Ready", Template = "The plugin is ready", Link = "sample")]
		public sealed partial class Ready;
	}
}
