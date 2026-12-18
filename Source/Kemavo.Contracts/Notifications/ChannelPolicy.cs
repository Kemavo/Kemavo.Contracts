namespace Kemavo.Contracts.Notifications;

/// <summary>
/// What the developer of a <see cref="NotificationType"/> decided for one <see cref="NotificationChannel"/>:
/// never, the user's choice with a default, or always. How it combines with the user's choices is
/// <see cref="NotificationRules.IsEnabled"/>.
/// </summary>
public enum ChannelPolicy
{
	/// <summary>Never sent on this channel. The settings panel shows no switch for it.</summary>
	Off = 0,

	/// <summary>The user may turn it off; until they choose, it is on.</summary>
	OptionalOn = 1,

	/// <summary>The user may turn it on; until they choose, it is off.</summary>
	OptionalOff = 2,

	/// <summary>
	/// Always sent; the user cannot turn it off, neither for the type nor through its group. For
	/// what the user must get, for example a security e-mail about a new sign-in.
	/// </summary>
	Required = 3,
}
