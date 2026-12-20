namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A notification group as the source generator builds it from a
/// <see cref="NotificationGroupAttribute"/>: a section of the notification settings, with the
/// channel defaults its notifications inherit. Reach it as the group class's generated
/// <c>Group</c> property, or through <see cref="INotificationCatalog.Groups"/>.
/// </summary>
/// <remarks>
/// The constructor is public so the generated code (in the plugin's assembly) can call it; declare
/// groups with the attribute, not by hand.
/// </remarks>
public sealed class NotificationGroup
{
	/// <summary>Builds a group. Normally called by generated code.</summary>
	/// <param name="parent">The enclosing group; null for a top-level group.</param>
	/// <param name="name">This level's name, for example <c>important</c>.</param>
	/// <param name="title">The name in the settings, in English (a translation key).</param>
	/// <param name="description">An optional sentence for the settings, in English (a translation key).</param>
	/// <param name="channels">On by default; null inherits from <paramref name="parent"/>.</param>
	/// <param name="configurable">The channels the user may change; null inherits from <paramref name="parent"/>.</param>
	/// <param name="locked">Channels taken out of the configurable ones here and below.</param>
	/// <param name="lifetime">How long its notifications stay, for example <c>"7d"</c>; null for never (when <paramref name="inheritLifetime"/> is false).</param>
	/// <param name="inheritLifetime">True: <paramref name="lifetime"/> was not given, take the parent's. False: use <paramref name="lifetime"/>, null included.</param>
	/// <param name="priority">How pressing its notifications are; null inherits from <paramref name="parent"/> (at the top, <see cref="NotificationPriority.Normal"/>).</param>
	/// <param name="order">Position among the groups with the same parent in the settings.</param>
	/// <param name="declaration">Where it is declared, for error messages, for example <c>"Plugin.ObservationNotifications (Plugin)"</c>.</param>
	/// <exception cref="ArgumentException">A name or text is not valid or too long (<see cref="NotificationLimits"/>).</exception>
	public NotificationGroup(
		NotificationGroup? parent,
		string name,
		string title,
		string? description = null,
		NotificationChannels? channels = null,
		NotificationChannels? configurable = null,
		NotificationChannels locked = NotificationChannels.None,
		string? lifetime = null,
		bool inheritLifetime = true,
		NotificationPriority? priority = null,
		int order = 0,
		string? declaration = null)
	{
		Name = NotificationKey.ValidateName(name, nameof(name));
		Title = NotificationKey.ValidateText(title, NotificationLimits.Title, nameof(title));
		Description = NotificationKey.ValidateOptionalText(description, NotificationLimits.Description, nameof(description));
		Parent = parent;
		Key = NotificationKey.Join(parent?.Key, name);
		Order = order;
		Lifetime = inheritLifetime && lifetime is null ? parent?.Lifetime : NotificationLifetime.Parse(lifetime, nameof(lifetime));
		Priority = NotificationRules.ValidPriority(priority, nameof(priority)) ?? parent?.Priority ?? NotificationPriority.Normal;
		Declaration = string.IsNullOrWhiteSpace(declaration) ? Key : declaration;
		(Channels, Configurable) = NotificationRules.Inherit(
			parent?.Channels ?? NotificationRules.DefaultChannels,
			parent?.Configurable ?? NotificationRules.DefaultConfigurable,
			channels, configurable, locked);
	}

	/// <summary>The full key, for example <c>observation.important</c>.</summary>
	public string Key { get; }

	/// <summary>This level's name, for example <c>important</c>.</summary>
	public string Name { get; }

	/// <summary>The name in the settings, in English (a translation key).</summary>
	public string Title { get; }

	/// <summary>A sentence for the settings, in English (a translation key); null when there is none.</summary>
	public string? Description { get; }

	/// <summary>The enclosing group; null for a top-level group.</summary>
	public NotificationGroup? Parent { get; }

	/// <summary>Position among the groups with the same parent, ascending.</summary>
	public int Order { get; }

	/// <summary>How long the notifications beneath stay unless they set their own, after inheritance; null for never.</summary>
	public TimeSpan? Lifetime { get; }

	/// <summary>How pressing the notifications beneath are unless they set their own, after inheritance.</summary>
	public NotificationPriority Priority { get; }

	/// <summary>The channels on by default beneath this group, after inheritance.</summary>
	public NotificationChannels Channels { get; }

	/// <summary>The channels the user may change beneath this group, after inheritance and locks.</summary>
	public NotificationChannels Configurable { get; }

	/// <summary>Where it is declared: the class and the assembly. Named in error messages.</summary>
	public string Declaration { get; }

	/// <summary>The key.</summary>
	public override string ToString() => Key;
}
