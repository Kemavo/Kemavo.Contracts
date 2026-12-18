namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The one rule that decides whether a user gets a notification type on a channel. The
/// notifications plugin sends by it and the settings panel shows by it, so they never disagree.
/// </summary>
public static class NotificationRules
{
	/// <summary>
	/// Whether a user whose explicit choices are <paramref name="choices"/> gets notifications of
	/// <paramref name="type"/> on <paramref name="channel"/>.
	/// </summary>
	/// <remarks>
	/// The rule, in order:
	/// <list type="number">
	/// <item>The type's policy for the channel is <see cref="ChannelPolicy.Off"/>: no. Choices are ignored.</item>
	/// <item>It is <see cref="ChannelPolicy.Required"/>: yes. Choices are ignored, a group's too.</item>
	/// <item>It is optional: the most specific explicit choice for the channel wins. First a choice
	/// on the type itself, then on its group, then on that group's parent, and so on up to the
	/// top-level group.</item>
	/// <item>No choice anywhere on that path: the default, on for <see cref="ChannelPolicy.OptionalOn"/>
	/// and off for <see cref="ChannelPolicy.OptionalOff"/>.</item>
	/// </list>
	/// A choice on a key outside the type's path (another type, another group) has no effect.
	/// Keys compare ordinally. If the same key and channel appear twice, the first one counts.
	/// </remarks>
	/// <param name="type">The notification type.</param>
	/// <param name="channel">The channel.</param>
	/// <param name="choices">The user's explicit choices (any number; those for other keys or channels are skipped).</param>
	/// <exception cref="ArgumentNullException"><paramref name="type"/> or <paramref name="choices"/> is null.</exception>
	public static bool IsEnabled(NotificationType type, NotificationChannel channel, IEnumerable<NotificationChoice> choices)
	{
		ArgumentNullException.ThrowIfNull(type);
		ArgumentNullException.ThrowIfNull(choices);

		var policy = type.Policy(channel);
		if (!IsOptional(policy))
			return policy == ChannelPolicy.Required;

		if (Choice(type.Key, channel, choices) is bool forType)
			return forType;

		for (var group = type.Group; group is not null; group = group.Parent)
		{
			if (Choice(group.Key, channel, choices) is bool forGroup)
				return forGroup;
		}

		return policy == ChannelPolicy.OptionalOn;
	}

	/// <summary>
	/// Whether the user may choose: <see cref="ChannelPolicy.OptionalOn"/> or
	/// <see cref="ChannelPolicy.OptionalOff"/>. Only then is a choice on the type stored, and a
	/// group's choice applies.
	/// </summary>
	public static bool IsOptional(ChannelPolicy policy) => policy is ChannelPolicy.OptionalOn or ChannelPolicy.OptionalOff;

	/// <summary>
	/// The user's explicit choice on <paramref name="key"/> (a group or a type) for
	/// <paramref name="channel"/>; null when there is none.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="key"/> or <paramref name="choices"/> is null.</exception>
	public static bool? Choice(string key, NotificationChannel channel, IEnumerable<NotificationChoice> choices)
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
}
