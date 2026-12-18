using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications.Sample;

// Declarations as a plugin writes them; the generator in Kemavo.Contracts.Generators implements them.

[NotificationGroup("observation", "Observations", Description = "Market observations you follow",
	Channels = NotificationChannels.Inbox | NotificationChannels.Push,
	Configurable = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential)]
public static partial class ObservationNotifications
{
	[Notification("commented", "Comment added", "{0} commented on {1}")]
	public static partial NotificationType Commented { get; }

	[NotificationGroup("important", "Important events", Order = 1)]
	public static partial class Important
	{
		[Notification("opened", "Observation opened", "Observation {0} was {1}", Description = "When an observation you follow opens")]
		public static partial NotificationType Opened { get; }

		// Push may be changed everywhere in Observations, but not here: it stays on.
		[Notification("closed", "Observation closed", "Observation {0} was closed", Locked = NotificationChannels.Push)]
		public static partial NotificationType Closed { get; }

		// Always e-mailed (required), push changes as in the group.
		[Notification("deleted", "Observation deleted", "Observation {0} was deleted",
			Channels = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential,
			Locked = NotificationChannels.Credential)]
		public static partial NotificationType Deleted { get; }
	}

	// Order 0: listed before Important although declared after it.
	[NotificationGroup("digest", "Digests")]
	public static partial class Digest
	{
		// Nothing on by default; only an e-mail the user may turn on.
		[Notification("weekly", "Weekly digest", "Your week: {0} observations",
			Channels = NotificationChannels.None, Configurable = NotificationChannels.Credential)]
		public static partial NotificationType Weekly { get; }
	}
}

// Nothing configurable: everything required.
[NotificationGroup("security", "Security",
	Channels = NotificationChannels.Inbox | NotificationChannels.Credential, Configurable = NotificationChannels.None)]
internal static partial class SecurityNotifications
{
	[Notification("sign-in", "New sign-in", "New sign-in from {0}")]
	internal static partial NotificationType SignIn { get; }
}

// A group nested in a plain class is a top-level group.
public static partial class SamplePlugin
{
	[NotificationGroup("sample", "Sample plugin")]
	public static partial class Notifications
	{
		[Notification("ready", "Ready", "The plugin is ready")]
		public static partial NotificationType Ready { get; }
	}
}
