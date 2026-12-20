namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The definition of a notification, as the source generator builds it from a
/// <see cref="NotificationAttribute"/>: one kind of thing that happened, for example "an observation
/// was liked". Reach it as the notification class's generated static <c>Definition</c> property, as
/// <see cref="Notification.Type"/> of an instance, or through <see cref="INotificationCatalog.Types"/>.
/// </summary>
/// <remarks>
/// The constructor is public so the generated code (in the plugin's assembly) can call it; declare
/// notifications with the attribute, not by hand.
/// </remarks>
public sealed class NotificationType
{
	/// <summary>
	/// The placeholder of <see cref="Collapsed"/> that the notifications plugin fills with how many
	/// notifications are folded into one item: <c>count</c>. Reserved: a template or link cannot use it.
	/// </summary>
	public const string CountPlaceholder = "count";

	/// <summary>
	/// The placeholder of <see cref="Collapsed"/> that the notifications plugin fills with the count
	/// less one ("Anna and 3 others"): <c>others</c>. Reserved: a template or link cannot use it.
	/// </summary>
	public const string OthersPlaceholder = "others";

	/// <summary>Builds a notification type. Normally called by generated code.</summary>
	/// <param name="group">The group it belongs to.</param>
	/// <param name="name">Its own name, for example <c>liked</c>.</param>
	/// <param name="title">The name in the settings, in English (a translation key).</param>
	/// <param name="template">The text, in English, as a translation key with named placeholders; may contain HTML.</param>
	/// <param name="link">The relative link with named placeholders.</param>
	/// <param name="collapsed">
	/// The text of several notifications shown as one, for example
	/// <c>"&lt;b&gt;{name}&lt;/b&gt; and {others} others liked your post"</c>; null when this type is never collapsed.
	/// </param>
	/// <param name="icon">The badge name, for example <c>like</c>; null for none.</param>
	/// <param name="description">An optional sentence for the settings, in English (a translation key).</param>
	/// <param name="lifetime">How long it stays, for example <c>"7d"</c>; null for never (when <paramref name="inheritLifetime"/> is false).</param>
	/// <param name="inheritLifetime">True: <paramref name="lifetime"/> was not given, take the group's. False: use <paramref name="lifetime"/>, null included.</param>
	/// <param name="priority">How pressing it is; null inherits from <paramref name="group"/>.</param>
	/// <param name="channels">On by default; null inherits from <paramref name="group"/>.</param>
	/// <param name="configurable">The channels the user may change; null inherits from <paramref name="group"/>.</param>
	/// <param name="locked">Channels taken out of the configurable ones.</param>
	/// <param name="order">Position among the notifications of the group in the settings.</param>
	/// <param name="declaration">Where it is declared, for error messages.</param>
	/// <exception cref="ArgumentNullException"><paramref name="group"/> is null.</exception>
	/// <exception cref="ArgumentException">
	/// A name, text, placeholder or lifetime is not valid or too long (<see cref="NotificationLimits"/>),
	/// the link is not relative, a template or link uses a reserved placeholder, or the collapsed
	/// template uses a placeholder the template does not have.
	/// </exception>
	public NotificationType(
		NotificationGroup group,
		string name,
		string title,
		string template,
		string link,
		string? collapsed = null,
		string? icon = null,
		string? description = null,
		string? lifetime = null,
		bool inheritLifetime = true,
		NotificationPriority? priority = null,
		NotificationChannels? channels = null,
		NotificationChannels? configurable = null,
		NotificationChannels locked = NotificationChannels.None,
		int order = 0,
		string? declaration = null)
	{
		ArgumentNullException.ThrowIfNull(group);
		Name = NotificationKey.ValidateName(name, nameof(name));
		Title = NotificationKey.ValidateText(title, NotificationLimits.Title, nameof(title));
		Template = NotificationKey.ValidateText(template, NotificationLimits.Template, nameof(template));
		Link = NotificationKey.ValidateText(link, NotificationLimits.Link, nameof(link));
		if (!NotificationTemplate.IsRelativeLink(link))
			throw new ArgumentException($"The link '{link}' must be a relative path, for example 'observations/{{slug}}'.", nameof(link));
		Icon = string.IsNullOrWhiteSpace(icon) ? null : NotificationKey.ValidateName(icon, nameof(icon), NotificationLimits.Icon);
		Description = NotificationKey.ValidateOptionalText(description, NotificationLimits.Description, nameof(description));
		Lifetime = inheritLifetime && lifetime is null ? group.Lifetime : NotificationLifetime.Parse(lifetime, nameof(lifetime));
		Priority = NotificationRules.ValidPriority(priority, nameof(priority)) ?? group.Priority;

		var placeholders = new List<string>();
		NotificationTemplate.Placeholders(template, placeholders, nameof(template));
		var inTemplate = placeholders.Count;
		NotificationTemplate.Placeholders(link, placeholders, nameof(link));
		if (placeholders.Contains(CountPlaceholder) || placeholders.Contains(OthersPlaceholder))
			throw new ArgumentException($"{{{CountPlaceholder}}} and {{{OthersPlaceholder}}} are reserved for the collapsed template; rename the placeholder.", nameof(template));
		Placeholders = placeholders;

		Collapsed = NotificationKey.ValidateOptionalText(collapsed, NotificationLimits.Template, nameof(collapsed));
		if (Collapsed is not null)
		{
			var used = new List<string>();
			NotificationTemplate.Placeholders(Collapsed, used, nameof(collapsed));
			foreach (var placeholder in used)
			{
				if (placeholder is CountPlaceholder or OthersPlaceholder)
					continue;

				// Only the template's own placeholders: those found in the link alone come after inTemplate.
				var index = placeholders.IndexOf(placeholder);
				if (index < 0 || index >= inTemplate)
					throw new ArgumentException($"The collapsed template uses {{{placeholder}}}, which the template does not have. It may use the template's placeholders, {{{CountPlaceholder}}} and {{{OthersPlaceholder}}}.", nameof(collapsed));
			}
		}

		Group = group;
		Key = NotificationKey.Join(group.Key, name);
		Order = order;
		Declaration = string.IsNullOrWhiteSpace(declaration) ? Key : declaration;
		(Channels, Configurable) = NotificationRules.Inherit(group.Channels, group.Configurable, channels, configurable, locked);
	}

	/// <summary>The full key, for example <c>observation.liked</c>.</summary>
	public string Key { get; }

	/// <summary>Its own name, for example <c>liked</c>.</summary>
	public string Name { get; }

	/// <summary>The name in the settings, in English (a translation key).</summary>
	public string Title { get; }

	/// <summary>A sentence for the settings, in English (a translation key); null when there is none.</summary>
	public string? Description { get; }

	/// <summary>
	/// The text, in English, as a translation key with named placeholders, for example
	/// <c>"&lt;b&gt;{name}&lt;/b&gt; liked your post"</c>. Trusted HTML; values are encoded into it.
	/// </summary>
	public string Template { get; }

	/// <summary>
	/// The text of several notifications of this type shown as one ("Anna and 99 others liked your
	/// post"): a translation key that may use the template's placeholders, <c>{count}</c> and
	/// <c>{others}</c>. Null: notifications of this type are never collapsed. Whether, when and how to
	/// collapse is the notifications plugin's choice; two notifications may be collapsed only when they
	/// have the same type, the same receiving user and the same rendered link.
	/// </summary>
	public string? Collapsed { get; }

	/// <summary>The relative link with named placeholders, for example <c>"posts/{slug}"</c>. See <see cref="RenderLink"/>.</summary>
	public string Link { get; }

	/// <summary>The badge on the image, for example <c>like</c>; null for none.</summary>
	public string? Icon { get; }

	/// <summary>
	/// How long a notification of this type stays: its own, else its group's (inherited level by
	/// level); null for never. A send's <see cref="Notification.Expires"/> overrides it. When it runs
	/// out the notifications plugin hides or deletes it, and clears it from the user's devices.
	/// </summary>
	public TimeSpan? Lifetime { get; }

	/// <summary>
	/// How pressing it is: its own, else its group's (inherited level by level), at the top
	/// <see cref="NotificationPriority.Normal"/>. A send's <see cref="Notification.Priority"/> overrides it.
	/// </summary>
	public NotificationPriority Priority { get; }

	/// <summary>
	/// The names of the placeholders of <see cref="Template"/> and then <see cref="Link"/>, each once, in
	/// order of first appearance: the parameters of the generated constructor and the values a
	/// notification carries, no more, no fewer.
	/// </summary>
	public IReadOnlyList<string> Placeholders { get; }

	/// <summary>The group it belongs to.</summary>
	public NotificationGroup Group { get; }

	/// <summary>Position among the notifications of the group in the settings, ascending. The bell lists by time.</summary>
	public int Order { get; }

	/// <summary>The channels on by default, after inheritance.</summary>
	public NotificationChannels Channels { get; }

	/// <summary>The channels the user may change, after inheritance and locks. The others stay at their default.</summary>
	public NotificationChannels Configurable { get; }

	/// <summary>Where it is declared: the class and the assembly. Named in error messages.</summary>
	public string Declaration { get; }

	/// <summary>
	/// The link with the values filled in, each URL-encoded (<see cref="Uri.EscapeDataString(string)"/>),
	/// and <c>{{</c>, <c>}}</c> as braces: <c>posts/{slug}</c> with <c>slug = "a b"</c> is
	/// <c>posts/a%20b</c>. Collapsing and withdrawing match on it, so always render it this way.
	/// </summary>
	/// <exception cref="ArgumentException">A placeholder of the link has no value.</exception>
	public string RenderLink(IReadOnlyDictionary<string, string> values)
	{
		ArgumentNullException.ThrowIfNull(values);
		try
		{
			return NotificationTemplate.RenderLink(Link, values);
		}
		catch (KeyNotFoundException exception)
		{
			throw new ArgumentException($"A placeholder of the link '{Link}' has no value.", nameof(values), exception);
		}
	}

	/// <summary>The key.</summary>
	public override string ToString() => Key;
}
