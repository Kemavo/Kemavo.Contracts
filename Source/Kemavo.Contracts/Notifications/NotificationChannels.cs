namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The ways a notification reaches a user, as flags. Every group and notification has two sets:
/// the channels on by default (<c>Channels</c>) and those the user may change (<c>Configurable</c>);
/// see <see cref="NotificationGroupAttribute"/>.
/// </summary>
/// <remarks>
/// The values are stored with the users' choices and never change meaning. How a notification is
/// delivered on a channel (which devices, which address, in which language) is the notifications
/// plugin's business, not the sender's.
/// </remarks>
[Flags]
public enum NotificationChannels
{
	/// <summary>No channel.</summary>
	None = 0,

	/// <summary>The bell: the in-app list of notifications (<see cref="INotificationInbox"/>).</summary>
	Inbox = 1,

	/// <summary>
	/// A push message to every device the user registered: phone, watch, desktop. There is no
	/// setting per device or per session.
	/// </summary>
	Push = 2,

	/// <summary>
	/// A message to the user's contact credential (a Zonit <c>Credential</c>): today the account's
	/// e-mail address, perhaps a phone number later. The notifications plugin picks the address.
	/// </summary>
	Credential = 4,
}
