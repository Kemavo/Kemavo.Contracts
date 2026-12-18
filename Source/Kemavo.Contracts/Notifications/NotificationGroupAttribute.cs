namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Declares a notification group: a <c>static partial class</c> whose notifications (and nested
/// groups) the user can switch per channel in one go. The source generator shipped in this
/// package turns it into a <see cref="NotificationGroup"/>, reachable as the class's generated
/// <c>Group</c> property, and lists it in the assembly's catalog.
/// </summary>
/// <remarks>
/// <para>Example:</para>
/// <code>
/// [NotificationGroup("observation", "Observations", Description = "Market observations you follow",
///     Configurable = NotificationChannels.Inbox | NotificationChannels.Push)]
/// public static partial class ObservationNotifications
/// {
///     [NotificationGroup("important", "Important events")]
///     public static partial class Important
///     {
///         [Notification("opened", "Observation opened", "Observation {0} was {1}")]
///         public static partial NotificationType Opened { get; }   // key: observation.important.opened
///     }
/// }
/// </code>
/// <para><b>Names.</b> Each level gives only its own name; the generator joins them with dots into
/// the key (<c>observation.important.opened</c>). A name is 1 to 64 characters of <c>a-z</c>,
/// <c>0-9</c>, <c>-</c>, <c>_</c>, starting with a letter and ending with a letter or digit; a key
/// is at most 128 characters. Keys are unique across every plugin, groups and notifications alike,
/// so start the top-level group with the plugin's name. A key never changes once released: the
/// users' choices are stored under it.</para>
/// <para><b>Channels.</b> <see cref="Channels"/> and <see cref="Configurable"/> are inherited from
/// the enclosing group when not set, and replace the inherited value when set; <see cref="Locked"/>
/// removes channels from <see cref="Configurable"/> here and below. The exact rule is
/// <see cref="NotificationRules.Inherit"/>. The generator tells "not set" from "set to
/// <see cref="NotificationChannels.None"/>", so do not read these properties at run time: use the
/// generated <see cref="NotificationGroup"/>.</para>
/// <para>A group nested in a plain class (not a group) is a top-level group. Every enclosing type
/// must be <c>partial</c>.</para>
/// </remarks>
/// <param name="name">This level's name, for example <c>observation</c>.</param>
/// <param name="title">The name shown in the settings panel, in English (a translation key), for example <c>"Observations"</c>.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class NotificationGroupAttribute(string name, string title) : Attribute
{
	/// <summary>This level's name, for example <c>observation</c>.</summary>
	public string Name { get; } = name;

	/// <summary>The name shown in the settings panel, in English (a translation key).</summary>
	public string Title { get; } = title;

	/// <summary>An optional sentence shown under the title in the settings panel, in English (a translation key).</summary>
	public string? Description { get; set; }

	/// <summary>
	/// The channels that are on by default for the notifications beneath. Not set: inherited from
	/// the enclosing group; at the top, <see cref="NotificationRules.DefaultChannels"/>.
	/// </summary>
	public NotificationChannels Channels { get; set; }

	/// <summary>
	/// The channels the user may switch on or off for the notifications beneath. A channel not in it
	/// stays at its default. Not set: inherited; at the top, <see cref="NotificationRules.DefaultConfigurable"/>.
	/// </summary>
	public NotificationChannels Configurable { get; set; }

	/// <summary>
	/// Channels removed from <see cref="Configurable"/> here and below (the inherited or the given
	/// one), so they stay at their default. A nested level may allow them again by setting its own
	/// <see cref="Configurable"/>.
	/// </summary>
	public NotificationChannels Locked { get; set; }

	/// <summary>Position among the groups with the same parent, ascending; ties go in declaration order.</summary>
	public int Order { get; set; }
}
