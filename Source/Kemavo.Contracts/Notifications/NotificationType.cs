namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification as the source generator builds it from a <see cref="NotificationAttribute"/>:
/// one kind of thing that happened, for example "an observation was opened". Pass it to
/// <see cref="INotifications.SendAsync(NotificationType, Zonit.Extensions.Owner, IReadOnlyList{string})"/>.
/// </summary>
/// <remarks>
/// The constructor is public so the generated code (in the plugin's assembly) can call it; declare
/// notifications with the attribute, not by hand.
/// </remarks>
public sealed class NotificationType
{
	/// <summary>Builds a notification type. Normally called by generated code.</summary>
	/// <param name="group">The group it belongs to.</param>
	/// <param name="name">Its own name, for example <c>opened</c>.</param>
	/// <param name="title">The name in the settings panel, in English (a translation key).</param>
	/// <param name="template">The text, in English, as a translation key with <c>{0}</c> placeholders.</param>
	/// <param name="description">An optional sentence for the settings panel, in English (a translation key).</param>
	/// <param name="channels">On by default; null inherits from <paramref name="group"/>.</param>
	/// <param name="configurable">The channels the user may change; null inherits from <paramref name="group"/>.</param>
	/// <param name="locked">Channels removed from the configurable ones.</param>
	/// <exception cref="ArgumentNullException"><paramref name="group"/> is null.</exception>
	/// <exception cref="ArgumentException">The name, title or template is not valid, or the key is longer than 128 characters.</exception>
	public NotificationType(
		NotificationGroup group,
		string name,
		string title,
		string template,
		string? description = null,
		NotificationChannels? channels = null,
		NotificationChannels? configurable = null,
		NotificationChannels locked = NotificationChannels.None)
	{
		ArgumentNullException.ThrowIfNull(group);
		Name = NotificationKey.ValidateName(name, nameof(name));
		ArgumentException.ThrowIfNullOrWhiteSpace(title);
		ArgumentException.ThrowIfNullOrWhiteSpace(template);

		Group = group;
		Key = NotificationKey.Join(group.Key, name);
		Title = title;
		Template = template;
		Description = string.IsNullOrWhiteSpace(description) ? null : description;
		(Channels, Configurable) = NotificationRules.Inherit(group.Channels, group.Configurable, channels, configurable, locked);
	}

	/// <summary>The full key, for example <c>observation.important.opened</c>.</summary>
	public string Key { get; }

	/// <summary>Its own name, for example <c>opened</c>.</summary>
	public string Name { get; }

	/// <summary>The name in the settings panel, in English (a translation key).</summary>
	public string Title { get; }

	/// <summary>The text, in English, as a translation key with <c>{0}</c> placeholders, for example <c>"Observation {0} was {1}"</c>.</summary>
	public string Template { get; }

	/// <summary>A sentence for the settings panel, in English (a translation key); null when there is none.</summary>
	public string? Description { get; }

	/// <summary>The group it belongs to.</summary>
	public NotificationGroup Group { get; }

	/// <summary>The channels on by default, after inheritance.</summary>
	public NotificationChannels Channels { get; }

	/// <summary>The channels the user may change, after inheritance and <c>Locked</c>. The others stay at their default.</summary>
	public NotificationChannels Configurable { get; }

	/// <summary>The key.</summary>
	public override string ToString() => Key;
}
