namespace Kemavo.Contracts.Notifications;

/// <summary>How a level (a group or a notification) inherits its channels. Used by the definitions' constructors.</summary>
internal static class NotificationRules
{
	/// <summary>The channels on by default at the top, when no group sets them: the inbox.</summary>
	public const NotificationChannels DefaultChannels = NotificationChannels.Inbox;

	/// <summary>The channels the user may change at the top, when no group sets them: the inbox.</summary>
	public const NotificationChannels DefaultConfigurable = NotificationChannels.Inbox;

	private const NotificationChannels Known = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential;

	/// <summary>
	/// <c>Channels</c> = declared, else inherited. <c>Configurable</c> = (declared, else inherited)
	/// without <paramref name="locked"/>.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">A value has a flag this version does not know.</exception>
	public static (NotificationChannels Channels, NotificationChannels Configurable) Inherit(
		NotificationChannels inheritedChannels,
		NotificationChannels inheritedConfigurable,
		NotificationChannels? channels,
		NotificationChannels? configurable,
		NotificationChannels locked)
	{
		ThrowIfUnknown(channels ?? NotificationChannels.None, nameof(channels));
		ThrowIfUnknown(configurable ?? NotificationChannels.None, nameof(configurable));
		ThrowIfUnknown(locked, nameof(locked));

		return (channels ?? inheritedChannels, (configurable ?? inheritedConfigurable) & ~locked);
	}

	private static void ThrowIfUnknown(NotificationChannels value, string parameterName)
	{
		if ((value & ~Known) != 0)
			throw new ArgumentOutOfRangeException(parameterName, value, "Unknown notification channel.");
	}
}
