namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Declares a notification: a <c>public static partial NotificationType Name { get; }</c> property
/// inside a <see cref="NotificationGroupAttribute">notification group</see>. The source generator
/// implements the property and lists the notification in the assembly's catalog.
/// </summary>
/// <remarks>
/// <code>
/// [Notification("opened", "Observation opened", "Observation {0} was {1}")]
/// public static partial NotificationType Opened { get; }
///
/// // Always e-mailed, the user cannot turn it off, though the group lets them change the e-mail:
/// [Notification("closed", "Observation closed", "Observation {0} was closed",
///     Channels = NotificationChannels.Inbox | NotificationChannels.Credential, Locked = NotificationChannels.Credential)]
/// public static partial NotificationType Closed { get; }
/// </code>
/// <para><see cref="Channels"/>, <see cref="Configurable"/> and <see cref="Locked"/> work as on
/// <see cref="NotificationGroupAttribute"/>: not set is inherited from the group, set replaces,
/// <see cref="Locked"/> subtracts from <see cref="Configurable"/>. See <see cref="NotificationRules.Inherit"/>.</para>
/// </remarks>
/// <param name="name">The notification's own name, for example <c>opened</c>; the key is the group's key, a dot and this.</param>
/// <param name="title">The name shown in the settings panel, in English (a translation key), for example <c>"Observation opened"</c>.</param>
/// <param name="template">
/// The text of the notification, in English, as a translation key with numbered placeholders, for
/// example <c>"Observation {0} was {1}"</c>. The code that displays it translates it in the reader's
/// culture and fills the placeholders with the send's arguments.
/// </param>
[AttributeUsage(AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
public sealed class NotificationAttribute(string name, string title, string template) : Attribute
{
	/// <summary>The notification's own name, for example <c>opened</c>.</summary>
	public string Name { get; } = name;

	/// <summary>The name shown in the settings panel, in English (a translation key).</summary>
	public string Title { get; } = title;

	/// <summary>The text as a translation key with <c>{0}</c> placeholders.</summary>
	public string Template { get; } = template;

	/// <summary>An optional sentence shown under the title in the settings panel, in English (a translation key).</summary>
	public string? Description { get; set; }

	/// <summary>The channels on by default. Not set: the group's.</summary>
	public NotificationChannels Channels { get; set; }

	/// <summary>The channels the user may change. Not set: the group's.</summary>
	public NotificationChannels Configurable { get; set; }

	/// <summary>Channels removed from <see cref="Configurable"/>: they stay at their default for this notification.</summary>
	public NotificationChannels Locked { get; set; }
}
