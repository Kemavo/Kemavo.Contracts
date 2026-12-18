namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user's notification settings, for the settings panel: which channel is on for which group
/// and type. The notifications plugin implements it and stores the choices
/// (<see cref="NotificationChoice"/>); the panel injects it.
/// </summary>
/// <remarks>
/// <para>Settings are per user and apply to every notification the user receives, also those sent
/// to an organization or project they belong to. There is no setting per device or session.</para>
/// <para>What a choice does is <see cref="NotificationRules.IsEnabled"/>: the most specific explicit
/// choice wins (type, then its group, then the parents), else the type's default.
/// <see cref="ChannelPolicy.Off"/> and <see cref="ChannelPolicy.Required"/> are never changed by a
/// choice.</para>
/// <para>The caller passes the user whose settings they are, normally the signed-in user; this
/// contract does no authorization of its own.</para>
/// </remarks>
public interface INotificationPreferences
{
	/// <summary>
	/// The settings tree of the user: the top-level groups, each with its nested groups and its
	/// types. Groups are ordered by <see cref="NotificationGroup.Order"/>, then key; types in their
	/// catalog's order. Groups with no types beneath them are left out.
	/// </summary>
	/// <param name="userId">Whose settings.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<IReadOnlyList<NotificationGroupSettings>> GetAsync(Guid userId, CancellationToken cancellationToken = default);

	/// <summary>
	/// Sets or resets the user's choice on a group or a type for one channel.
	/// </summary>
	/// <param name="userId">Whose settings.</param>
	/// <param name="key">The key of a group (applies to the optional types beneath it) or of a type.</param>
	/// <param name="channel">The channel.</param>
	/// <param name="enabled">On or off; null removes the choice, so the group's choice or the type's default applies again.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	/// <exception cref="ArgumentException">
	/// No catalog has <paramref name="key"/>, or <paramref name="enabled"/> is not null and
	/// <paramref name="key"/> is a type whose policy for <paramref name="channel"/> is not optional
	/// (<see cref="ChannelPolicy.Off"/> or <see cref="ChannelPolicy.Required"/>). Resetting (null) is always accepted.
	/// </exception>
	ValueTask SetAsync(Guid userId, string key, NotificationChannel channel, bool? enabled, CancellationToken cancellationToken = default);
}
