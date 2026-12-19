namespace Kemavo.Contracts.Notifications;

/// <summary>What changed in a user's inbox.</summary>
public enum NotificationChangeKind
{
	/// <summary>New notifications arrived in the inbox, or an item changed: another notification was collapsed into it, or one was withdrawn from it.</summary>
	Created = 0,

	/// <summary>Notifications were marked read (clicked).</summary>
	Read = 1,

	/// <summary>The user opened the bell: everything is seen and the badge is zero.</summary>
	Seen = 2,

	/// <summary>Notifications left the inbox: withdrawn by the sender, or expired.</summary>
	Removed = 3,
}
