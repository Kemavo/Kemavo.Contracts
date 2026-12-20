namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Declares a notification group: a <c>static partial class</c> holding notifications (classes
/// marked <see cref="NotificationAttribute"/>) and nested groups. The source generator shipped in
/// this package turns it into a <see cref="NotificationGroup"/>, reachable as the class's generated
/// <c>Group</c> property (and its key as the <c>Key</c> constant), and lists it in the assembly's
/// catalog.
/// </summary>
/// <remarks>
/// <code>
/// [NotificationGroup("observation", "Observations", Description = "Market observations you follow",
///     Configurable = NotificationChannels.Inbox | NotificationChannels.Push)]
/// public static partial class ObservationNotifications
/// {
///     [NotificationGroup("important", "Important events")]
///     public static partial class Important
///     {
///         [Notification("opened", "Observation opened", Template = "Observation &lt;b&gt;{name}&lt;/b&gt; was {state}", Link = "observations/{slug}")]
///         public sealed partial class Opened;   // key: observation.important.opened
///     }
/// }
/// </code>
/// <para><b>Names.</b> Each level gives only its own name; the generator joins them with dots into
/// the key. A name is 1 to 64 characters of <c>a-z</c>, <c>0-9</c>, <c>-</c>, <c>_</c>, starting
/// with a letter and ending with a letter or digit; a key is at most 128 characters. Keys are unique
/// across every plugin, groups and notifications alike, so name the top-level group after the
/// plugin. In one assembly the generator reports a duplicate (KN0002, KN0009); across assemblies
/// <see cref="NotificationCatalog"/> throws at startup. A key never changes once released: the
/// users' choices are stored under it.</para>
/// <para><b>Texts</b> are in English (translation keys): the title at most 100 characters, the
/// description at most 300 (<see cref="NotificationLimits"/>).</para>
/// <para><b>Channels.</b> Every level, group or notification, has two sets of channels: those on by
/// default (<see cref="Channels"/>) and those the user may change (<see cref="Configurable"/>). A
/// channel outside <see cref="Configurable"/> stays at its default: on and not changeable is
/// required, off and not changeable is never sent. A level that does not set a property inherits
/// it from the level above; one that sets it replaces it. <see cref="Locked"/> then takes channels
/// out of <see cref="Configurable"/>, here and below. So it works level by level: grandparent,
/// parent, child. At the top, without a group that says otherwise, both are
/// <see cref="NotificationChannels.Inbox"/>. A level below can allow a locked channel again only by
/// setting its own <see cref="Configurable"/>.</para>
/// <para>The generator tells "not set" from "set to <see cref="NotificationChannels.None"/>", so do
/// not read these properties at run time: use the generated <see cref="NotificationGroup"/>. A group
/// nested in a plain class is a top-level group. Every enclosing type must be <c>partial</c>.</para>
/// </remarks>
/// <param name="name">This level's name, for example <c>observation</c>.</param>
/// <param name="title">The name shown in the settings, in English (a translation key), at most 100 characters.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class NotificationGroupAttribute(string name, string title) : Attribute
{
	/// <summary>This level's name, for example <c>observation</c>.</summary>
	public string Name { get; } = name;

	/// <summary>The name shown in the settings, in English (a translation key), at most 100 characters.</summary>
	public string Title { get; } = title;

	/// <summary>An optional sentence shown under the title, in English (a translation key), at most 300 characters.</summary>
	public string? Description { get; set; }

	/// <summary>The channels on by default beneath. Not set: inherited; at the top, <see cref="NotificationChannels.Inbox"/>.</summary>
	public NotificationChannels Channels { get; set; }

	/// <summary>The channels the user may change beneath. Not set: inherited; at the top, <see cref="NotificationChannels.Inbox"/>.</summary>
	public NotificationChannels Configurable { get; set; }

	/// <summary>
	/// How long the notifications beneath stay unless a lower level sets its own: a whole number and
	/// <c>m</c>, <c>h</c> or <c>d</c>, for example <c>"7d"</c>. Not written: inherited; at the top,
	/// never. <c>Lifetime = null</c> written out: never, here and below, even when a parent has one.
	/// </summary>
	public string? Lifetime { get; set; }

	/// <summary>
	/// How pressing the notifications beneath are (<see cref="NotificationPriority"/>). Not written:
	/// inherited; at the top, <see cref="NotificationPriority.Normal"/>.
	/// </summary>
	public NotificationPriority Priority { get; set; }

	/// <summary>Channels taken out of <see cref="Configurable"/> here and below, so they stay at their default.</summary>
	public NotificationChannels Locked { get; set; }

	/// <summary>
	/// Position among the groups with the same parent in the settings, ascending; ties go in
	/// declaration order. It orders the settings only: the bell lists notifications by time.
	/// </summary>
	public int Order { get; set; }
}
