namespace Kemavo.Contracts.Notifications;

/// <summary>What changed in a user's inbox.</summary>
public enum NotificationChangeKind
{
	/// <summary>New notifications arrived in the inbox.</summary>
	Created = 0,

	/// <summary>Notifications were marked read (clicked).</summary>
	Read = 1,

	/// <summary>The user opened the bell: everything is seen and the badge is zero.</summary>
	Seen = 2,
}
