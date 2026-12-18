namespace Kemavo.Contracts.Notifications;

/// <summary>
/// A group of notification types, shown as one section of the notification settings: the
/// "ready-made bundle" a user can switch per channel in one go. Groups nest, for example
/// Observations &gt; Important events. Declared in code as a <c>static readonly</c> field next to
/// the types that use it, and reached through their <see cref="NotificationType.Group"/>.
/// </summary>
/// <remarks>
/// <para>A user's choice on a group applies to every type beneath it (in nested groups too) whose
/// policy for that channel is optional, unless a more specific choice (a nested group or the type
/// itself) says otherwise. It never changes <see cref="ChannelPolicy.Required"/> or
/// <see cref="ChannelPolicy.Off"/>. The exact rule is <see cref="NotificationRules.IsEnabled"/>.</para>
/// <para>Groups belong to the plugin that declares them: a plugin puts its types in its own groups,
/// never in another plugin's.</para>
/// </remarks>
public sealed record NotificationGroup
{
	/// <summary>Declares a group.</summary>
	/// <param name="key">
	/// Stable key, unique across every group and type of every plugin (they share one key space,
	/// because user choices are stored by key): 1 to 128 characters of <c>a-z</c>, <c>0-9</c>,
	/// <c>.</c>, <c>-</c>, <c>_</c>, starting and ending with a letter or digit. Start it with the
	/// plugin's name, for example <c>observations</c> or <c>observations.important</c>. It never
	/// changes once released: the users' choices are stored under it.
	/// </param>
	/// <param name="title">The group's name in the settings panel; a translation key, for example <c>"Important events"</c>.</param>
	/// <param name="parent">The group this one is nested in; null for a top-level group.</param>
	/// <param name="order">Position among the groups with the same parent, ascending; ties go by key.</param>
	/// <exception cref="ArgumentException">The key or the title is not valid.</exception>
	public NotificationGroup(string key, string title, NotificationGroup? parent = null, int order = 0)
	{
		Key = NotificationKey.Validate(key, nameof(key));
		ArgumentException.ThrowIfNullOrWhiteSpace(title);
		Title = title;
		Parent = parent;
		Order = order;
	}

	/// <summary>Stable key, for example <c>observations.important</c>.</summary>
	public string Key { get; }

	/// <summary>The group's name in the settings panel; a translation key.</summary>
	public string Title { get; }

	/// <summary>The group this one is nested in; null for a top-level group.</summary>
	public NotificationGroup? Parent { get; }

	/// <summary>Position among the groups with the same parent, ascending; ties go by key.</summary>
	public int Order { get; }
}
