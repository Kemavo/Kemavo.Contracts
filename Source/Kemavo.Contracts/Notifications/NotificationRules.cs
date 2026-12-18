namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The two rules of notification channels, in one place: how a level inherits its channels
/// (<see cref="Inherit"/>, used when the definitions are built) and whether a user gets a
/// notification on a channel (<see cref="IsEnabled"/>, used by the notifications plugin when it
/// sends and by the settings panel when it shows the switches). So they never disagree.
/// </summary>
public static class NotificationRules
{
	/// <summary>The channels on by default at the top, when no group sets them: the inbox.</summary>
	public const NotificationChannels DefaultChannels = NotificationChannels.Inbox;

	/// <summary>The channels the user may change at the top, when no group sets them: the inbox.</summary>
	public const NotificationChannels DefaultConfigurable = NotificationChannels.Inbox;

	/// <summary>Every channel this version knows, one flag each, in order. The settings panel draws a column per item.</summary>
	public static IReadOnlyList<NotificationChannels> KnownChannels { get; } =
		[NotificationChannels.Inbox, NotificationChannels.Push, NotificationChannels.Credential];

	private const NotificationChannels Known = NotificationChannels.Inbox | NotificationChannels.Push | NotificationChannels.Credential;

	/// <summary>
	/// The channels of one level (a group or a notification) from those of the level above and what
	/// the level declares.
	/// </summary>
	/// <remarks>
	/// <list type="number">
	/// <item><c>Channels</c> = <paramref name="channels"/> when declared, else <paramref name="inheritedChannels"/>.</item>
	/// <item><c>Configurable</c> = (<paramref name="configurable"/> when declared, else
	/// <paramref name="inheritedConfigurable"/>) without <paramref name="locked"/>.</item>
	/// </list>
	/// At the top the inherited values are <see cref="DefaultChannels"/> and <see cref="DefaultConfigurable"/>.
	/// What results for one channel:
	/// <list type="table">
	/// <listheader><term>in Channels / in Configurable</term><description>meaning</description></listheader>
	/// <item><term>yes / no</term><description>required: always sent, the user cannot turn it off</description></item>
	/// <item><term>yes / yes</term><description>on until the user turns it off</description></item>
	/// <item><term>no / yes</term><description>off until the user turns it on</description></item>
	/// <item><term>no / no</term><description>never sent; the settings panel shows no switch</description></item>
	/// </list>
	/// A level below can allow a locked channel again only by declaring its own <c>Configurable</c>.
	/// </remarks>
	/// <param name="inheritedChannels">The level above's <c>Channels</c>.</param>
	/// <param name="inheritedConfigurable">The level above's <c>Configurable</c>.</param>
	/// <param name="channels">What this level declares; null when it declares nothing.</param>
	/// <param name="configurable">What this level declares; null when it declares nothing.</param>
	/// <param name="locked">What this level locks.</param>
	/// <exception cref="ArgumentOutOfRangeException">A value has a flag this version does not know.</exception>
	public static (NotificationChannels Channels, NotificationChannels Configurable) Inherit(
		NotificationChannels inheritedChannels,
		NotificationChannels inheritedConfigurable,
		NotificationChannels? channels,
		NotificationChannels? configurable,
		NotificationChannels locked)
	{
		ThrowIfUnknown(inheritedChannels, nameof(inheritedChannels));
		ThrowIfUnknown(inheritedConfigurable, nameof(inheritedConfigurable));
		ThrowIfUnknown(channels ?? NotificationChannels.None, nameof(channels));
		ThrowIfUnknown(configurable ?? NotificationChannels.None, nameof(configurable));
		ThrowIfUnknown(locked, nameof(locked));

		return (channels ?? inheritedChannels, (configurable ?? inheritedConfigurable) & ~locked);
	}

	/// <summary>
	/// Whether a user whose explicit choices are <paramref name="choices"/> gets
	/// <paramref name="type"/> on <paramref name="channel"/>.
	/// </summary>
	/// <remarks>
	/// <list type="number">
	/// <item>The channel is not in the type's <see cref="NotificationType.Configurable"/>: its default
	/// decides (in <see cref="NotificationType.Channels"/> or not). Choices are ignored, a group's too.</item>
	/// <item>Otherwise the most specific explicit choice for the channel wins: on the type itself,
	/// then on its group, then on that group's parent, up to the top.</item>
	/// <item>No choice on that path: the default.</item>
	/// </list>
	/// A choice on a key outside the type's path has no effect. Keys compare ordinally. If the same
	/// key and channel appear twice, the first one counts.
	/// </remarks>
	/// <param name="type">The notification type.</param>
	/// <param name="channel">Exactly one channel.</param>
	/// <param name="choices">The user's explicit choices; those for other keys or channels are skipped.</param>
	/// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="choices"/> is null.</exception>
	/// <exception cref="ArgumentException"><paramref name="channel"/> is not exactly one known channel.</exception>
	public static bool IsEnabled(NotificationType type, NotificationChannels channel, IEnumerable<NotificationChoice> choices)
	{
		ArgumentNullException.ThrowIfNull(type);
		ArgumentNullException.ThrowIfNull(choices);
		ThrowIfNotOne(channel);

		var byDefault = (type.Channels & channel) != 0;
		if ((type.Configurable & channel) == 0)
			return byDefault;

		if (Choice(type.Key, channel, choices) is bool forType)
			return forType;

		for (var group = type.Group; group is not null; group = group.Parent)
		{
			if (Choice(group.Key, channel, choices) is bool forGroup)
				return forGroup;
		}

		return byDefault;
	}

	/// <summary>
	/// The user's explicit choice on <paramref name="key"/> (a group or a notification) for
	/// <paramref name="channel"/>; null when there is none.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="key"/> or <paramref name="choices"/> is null.</exception>
	public static bool? Choice(string key, NotificationChannels channel, IEnumerable<NotificationChoice> choices)
	{
		ArgumentNullException.ThrowIfNull(key);
		ArgumentNullException.ThrowIfNull(choices);

		foreach (var choice in choices)
		{
			if (choice is not null && choice.Channel == channel && string.Equals(choice.Key, key, StringComparison.Ordinal))
				return choice.Enabled;
		}

		return null;
	}

	private static void ThrowIfUnknown(NotificationChannels value, string parameterName)
	{
		if ((value & ~Known) != 0)
			throw new ArgumentOutOfRangeException(parameterName, value, "Unknown notification channel.");
	}

	private static void ThrowIfNotOne(NotificationChannels channel)
	{
		if (channel == NotificationChannels.None || (channel & ~Known) != 0 || (channel & (channel - 1)) != 0)
			throw new ArgumentException($"Expected exactly one channel, got '{channel}'.", nameof(channel));
	}
}
