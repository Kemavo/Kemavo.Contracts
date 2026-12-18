namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A user's notification settings, for the settings panel: which channel is on for which group
/// and notification. The notifications plugin implements it and stores the choices
/// (<see cref="NotificationChoice"/>); the panel injects it.
/// </summary>
/// <remarks>
/// <para>Settings are per user and apply to every notification the user receives, also those sent
/// to an organization or project they belong to. There is no setting per device or session.</para>
/// <para>What a choice does is <see cref="NotificationRules.IsEnabled"/>: only channels in a
/// notification's <see cref="NotificationType.Configurable"/> can change; the most specific explicit
/// choice wins (notification, then its group, then the parents), else the default.</para>
/// <para>The caller passes the user whose settings they are, normally the signed-in user; this
/// contract does no authorization of its own.</para>
/// </remarks>
public interface INotificationPreferences
{
	/// <summary>
	/// The settings tree of the user: the top-level groups, each with its nested groups and its
	/// notifications, in catalog order. Groups with no notifications beneath them are left out.
	/// </summary>
	/// <param name="userId">Whose settings.</param>
	/// <param name="cancellationToken">Cancels the query.</param>
	ValueTask<IReadOnlyList<NotificationGroupSettings>> GetAsync(Guid userId, CancellationToken cancellationToken = default);

	/// <summary>Sets or resets the user's choice on a group or a notification for one channel.</summary>
	/// <param name="userId">Whose settings.</param>
	/// <param name="key">The key of a group (applies to the notifications beneath it where the channel is configurable) or of a notification.</param>
	/// <param name="channel">Exactly one channel.</param>
	/// <param name="enabled">On or off; null removes the choice, so the group's choice or the default applies again.</param>
	/// <param name="cancellationToken">Cancels the change.</param>
	/// <exception cref="ArgumentException">
	/// No catalog has <paramref name="key"/>; <paramref name="channel"/> is not exactly one channel;
	/// or <paramref name="enabled"/> is not null and <paramref name="key"/> is a notification whose
	/// <see cref="NotificationType.Configurable"/> lacks <paramref name="channel"/>. Resetting (null) is always accepted.
	/// </exception>
	ValueTask SetAsync(Guid userId, string key, NotificationChannels channel, bool? enabled, CancellationToken cancellationToken = default);
}
