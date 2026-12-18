namespace Kemavo.Contracts.Notifications;

/// <summary>
/// One kind of notification a plugin sends, for example "an observation was opened". Declared in
/// code as a <c>static readonly</c> field, the way exceptions are, and passed to
/// <see cref="INotifications.SendAsync(NotificationType, Zonit.Extensions.Owner, IReadOnlyList{string})"/>.
/// The plugin lists its types in an <see cref="INotificationCatalog"/> registered at startup.
/// </summary>
/// <remarks>
/// <para>Example:</para>
/// <code>
/// public static class ObservationNotifications
/// {
///     public static readonly NotificationGroup Observations = new("observations", "Observations");
///
///     public static readonly NotificationType Opened = new("observations.opened", Observations, "Observation {0} was {1}")
///     {
///         Title = "Observation opened",
///         Push = ChannelPolicy.OptionalOn,
///         Email = ChannelPolicy.OptionalOff,
///     };
/// }
/// </code>
/// <para>Declare a group above the types that use it: static fields are initialized in the order
/// they are written, and a type whose group is still null throws when the class is first used.</para>
/// <para>Every channel has a policy. Unless set: <see cref="Inbox"/> is
/// <see cref="ChannelPolicy.OptionalOn"/>, <see cref="Push"/> and <see cref="Email"/> are
/// <see cref="ChannelPolicy.Off"/>, so a costly channel is used only when the developer asks for it.</para>
/// </remarks>
public sealed record NotificationType
{
	/// <summary>Declares a notification type.</summary>
	/// <param name="key">
	/// Stable key, unique across every group and type of every plugin: 1 to 128 characters of
	/// <c>a-z</c>, <c>0-9</c>, <c>.</c>, <c>-</c>, <c>_</c>, starting and ending with a letter or
	/// digit. Start it with the plugin's name, for example <c>observations.opened</c>. It never
	/// changes once released: notifications and the users' choices are stored under it.
	/// </param>
	/// <param name="group">The group the type is shown in, in the settings panel.</param>
	/// <param name="template">
	/// The text of the notification as a translation key with numbered placeholders, for example
	/// <c>"Observation {0} was {1}"</c>. The code that displays a notification translates it in the
	/// reader's culture and fills <c>{0}</c>, <c>{1}</c>... with the arguments of the send.
	/// </param>
	/// <exception cref="ArgumentNullException">
	/// <paramref name="group"/> is null, usually because the group's field is declared below the type's.
	/// </exception>
	/// <exception cref="ArgumentException">The key or the template is not valid.</exception>
	public NotificationType(string key, NotificationGroup group, string template)
	{
		Key = NotificationKey.Validate(key, nameof(key));
		if (group is null)
			throw new ArgumentNullException(nameof(group), $"Notification type '{key}' has no group. Declare the group's static field above the type's: static fields are initialized in the order they are written.");
		ArgumentException.ThrowIfNullOrWhiteSpace(template);
		Group = group;
		Template = template;
	}

	/// <summary>Stable key, for example <c>observations.opened</c>.</summary>
	public string Key { get; }

	/// <summary>The group the type is shown in.</summary>
	public NotificationGroup Group { get; }

	/// <summary>The text as a translation key with <c>{0}</c> placeholders, for example <c>"Observation {0} was {1}"</c>.</summary>
	public string Template { get; }

	/// <summary>
	/// The type's name in the settings panel, a translation key, for example
	/// <c>"Observation opened"</c>. Null: the panel shows <see cref="Template"/>.
	/// </summary>
	public string? Title { get; init; }

	/// <summary>The bell (in-app list). Default <see cref="ChannelPolicy.OptionalOn"/>.</summary>
	public ChannelPolicy Inbox { get; init; } = ChannelPolicy.OptionalOn;

	/// <summary>A push message to all the user's devices. Default <see cref="ChannelPolicy.Off"/>.</summary>
	public ChannelPolicy Push { get; init; } = ChannelPolicy.Off;

	/// <summary>An e-mail. Default <see cref="ChannelPolicy.Off"/>.</summary>
	public ChannelPolicy Email { get; init; } = ChannelPolicy.Off;

	/// <summary>
	/// The policy for <paramref name="channel"/>: <see cref="Inbox"/>, <see cref="Push"/> or
	/// <see cref="Email"/>; <see cref="ChannelPolicy.Off"/> for any other value.
	/// </summary>
	public ChannelPolicy Policy(NotificationChannel channel) => channel switch
	{
		NotificationChannel.Inbox => Inbox,
		NotificationChannel.Push => Push,
		NotificationChannel.Email => Email,
		_ => ChannelPolicy.Off,
	};
}
