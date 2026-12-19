using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications.Sample;

// Declarations as a plugin writes them; the generator in Kemavo.Contracts.Generators completes them.

// Grandparent: push on and changeable everywhere beneath, e-mail changeable but off.
[NotificationGroup("observation", "Observations", Description = "Market observations you follow",
	Channels = NotificationChannels.Inbox | NotificationChannels.Push,
	Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
	[Notification("commented", "New comment", Icon = "comment",
		Template = "<b>{author}</b> commented on {observation}: {excerpt}",
		Link = "observations/{slug}#comment-{commentId}")]
	public static partial class Commented;

	// Collapsible: "Anna and 3 others liked Gas".
	[Notification("liked", "Observation liked", Icon = "like",
		Template = "<b>{name}</b> liked {observation}",
		Collapsed = "<b>{name}</b> and {others} others liked {observation}",
		Link = "observations/{slug}")]
	public static partial class Liked;

	// Parent: locks push for everything beneath it.
	[NotificationGroup("important", "Important events", Order = 1, Locked = NotificationChannels.Push)]
	public static partial class Important
	{
		// Order 2: listed after Closed although declared first.
		[Notification("opened", "Observation opened", Icon = "eye", Order = 2, Description = "When an observation you follow opens",
			Template = "Observation <b>{name}</b> was {state}", Link = "observations/{slug}")]
		public static partial class Opened;

		[Notification("closed", "Observation closed", Icon = "lock", Order = 1,
			Template = "Observation <b>{name}</b> was closed", Link = "observations/{slug}")]
		public static partial class Closed;

		// Override: allows push again here, and makes the e-mail required.
		[Notification("deleted", "Observation deleted",
			Channels = NotificationChannels.Inbox | NotificationChannels.Credential,
			Configurable = NotificationChannels.Inbox | NotificationChannels.Push,
			Template = "Observation <b>{name}</b> was deleted", Link = "observations")]
		public static partial class Deleted;
	}

	// Order 0: listed before Important although declared after it.
	[NotificationGroup("digest", "Digests")]
	public static partial class Digest
	{
		// Nothing on by default; only an e-mail the user may turn on. A keyword as a placeholder.
		[Notification("weekly", "Weekly digest", Channels = NotificationChannels.None, Configurable = NotificationChannels.Credential,
			Template = "Your week: {count} observations, {event} first {{beta}}", Link = "digests")]
		public static partial class Weekly;
	}
}

// Nothing configurable: everything required.
[NotificationGroup("security", "Security",
	Channels = NotificationChannels.Inbox | NotificationChannels.Credential, Configurable = NotificationChannels.None)]
internal static partial class SecurityNotifications
{
	[Notification("sign-in", "New sign-in", Icon = "shield", Template = "New sign-in from {device}", Link = "account/sessions")]
	internal static partial class SignIn;
}

// A group nested in a plain class is a top-level group.
public static partial class SamplePlugin
{
	[NotificationGroup("sample", "Sample plugin")]
	public static partial class Notifications
	{
		[Notification("ready", "Ready", Template = "The plugin is ready", Link = "sample")]
		public static partial class Ready;
	}
}
