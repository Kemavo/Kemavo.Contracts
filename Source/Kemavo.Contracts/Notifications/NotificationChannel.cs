namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A way a notification reaches a user. Every <see cref="NotificationType"/> sets a
/// <see cref="ChannelPolicy"/> for each channel.
/// </summary>
/// <remarks>
/// The values are stored (with the user's choices) and never change meaning. A channel added later
/// (an SMS channel is planned; it is costly, so it is not offered yet) is <see cref="ChannelPolicy.Off"/>
/// for every type that does not set it, so adding one never starts sending anything.
/// </remarks>
public enum NotificationChannel
{
	/// <summary>The bell: the in-app list of notifications (<see cref="INotificationInbox"/>).</summary>
	Inbox = 0,

	/// <summary>
	/// A push message to every device the user registered: phone, watch, desktop. A push plugin
	/// owns the devices (<see cref="INotificationPushChannel"/>). There is no setting per device or
	/// per session: the user turns push on or off for a type or a group, on all devices at once.
	/// </summary>
	Push = 1,

	/// <summary>An e-mail to the account's address (<see cref="INotificationEmailChannel"/>).</summary>
	Email = 2,
}
