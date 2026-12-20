namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Declares a notification: a <c>sealed partial class</c> directly inside a
/// <see cref="NotificationGroupAttribute">notification group</see>, built with <c>new</c> like an
/// event. The source generator makes it derive from <see cref="Notification"/> and adds a public
/// constructor with one <see cref="string"/> parameter per placeholder of <see cref="Template"/> and
/// <see cref="Link"/>, in order of first appearance, so a missing or extra value does not compile;
/// the <c>Key</c> constant; and the static <c>Definition</c> (the <see cref="NotificationType"/>).
/// </summary>
/// <remarks>
/// <code>
/// [Notification("commented", "New comment", Icon = "comment", Order = 1, Lifetime = "30d",
///     Template = "&lt;b&gt;{author}&lt;/b&gt; commented on {observation}: {excerpt}",
///     Link = "observations/{slug}#comment-{commentId}")]
/// public sealed partial class Commented;
///
/// // generated: public Commented(string author, string observation, string excerpt, string slug, string commentId)
/// await notifications.SendAsync(owner, new Commented("Anna", "Gas", "Nice", "gas-1", "42") { Image = anna.AvatarUrl });
/// </code>
/// <para><b>Placeholders</b> are <c>{name}</c> with a C# identifier; <c>{{</c> and <c>}}</c> are
/// literal braces. A name used in both the template and the link is one parameter. <c>{count}</c> and
/// <c>{others}</c> are reserved for <see cref="Collapsed"/>.</para>
/// <para><b>The template may contain HTML</b> (it comes from code and from translations, which are
/// trusted); the values never may. The code that displays a notification translates the template,
/// HTML-encodes every value and only then fills the placeholders, the same rule as Zonit's
/// <c>TM()</c>. Values often carry user content (a name, a comment), so this is what prevents XSS.</para>
/// <para><b>The link</b> is a relative path, required for every notification, for example
/// <c>observations/{slug}</c>: a page of the site counted from where the site is mounted, and in a
/// mobile app the same path through universal or app links. Values are URL-encoded into it
/// (<see cref="Uri.EscapeDataString(string)"/>). It cannot hold a scheme or a host.</para>
/// <para><b>Lengths</b> (<see cref="NotificationLimits"/>), checked by the generator: name 64, title
/// 100, description 300, template and collapsed template 500, link 200, icon 32.</para>
/// <para><see cref="Channels"/>, <see cref="Configurable"/>, <see cref="Locked"/> and
/// <see cref="Lifetime"/> work as on <see cref="NotificationGroupAttribute"/>.</para>
/// </remarks>
/// <param name="name">The notification's own name, for example <c>opened</c>; the key is the group's key, a dot and this.</param>
/// <param name="title">The name shown in the settings, in English (a translation key), at most 100 characters.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class NotificationAttribute(string name, string title) : Attribute
{
	/// <summary>The notification's own name, for example <c>opened</c>.</summary>
	public string Name { get; } = name;

	/// <summary>The name shown in the settings, in English (a translation key).</summary>
	public string Title { get; } = title;

	/// <summary>
	/// Required. The text, in English, as a translation key with named placeholders, for example
	/// <c>"Observation &lt;b&gt;{name}&lt;/b&gt; was {state}"</c>. May contain HTML. At most 500 characters.
	/// </summary>
	public string Template { get; set; } = string.Empty;

	/// <summary>Required. The relative link with named placeholders, for example <c>"observations/{slug}"</c>. At most 200 characters.</summary>
	public string Link { get; set; } = string.Empty;

	/// <summary>
	/// Optional. The text of several notifications of this type shown as one, for example
	/// <c>"&lt;b&gt;{name}&lt;/b&gt; and {others} others liked your post"</c> next to the template
	/// <c>"&lt;b&gt;{name}&lt;/b&gt; liked your post"</c>. It may use the template's placeholders and two
	/// the notifications plugin fills: <c>{count}</c>, how many notifications the item stands for, and
	/// <c>{others}</c>, the count less one. At most 500 characters. Not set: never collapsed.
	/// </summary>
	/// <remarks>
	/// Collapsing itself (whether, within which time window, how it is stored) is the notifications
	/// plugin's choice. Two notifications may be collapsed only when they have the same type, the same
	/// receiving user and the same rendered link.
	/// </remarks>
	public string? Collapsed { get; set; }

	/// <summary>
	/// The small badge on the image, naming the kind of notification, for example <c>comment</c> or
	/// <c>like</c>: <c>a-z</c>, <c>0-9</c>, <c>-</c>, <c>_</c>, at most 32 characters. The code that
	/// displays notifications maps it to a picture. Not set: no badge.
	/// </summary>
	public string? Icon { get; set; }

	/// <summary>An optional sentence shown under the title in the settings, in English (a translation key), at most 300 characters.</summary>
	public string? Description { get; set; }

	/// <summary>
	/// How long the notification stays: a whole number and <c>m</c>, <c>h</c> or <c>d</c>, from 1 minute
	/// to 365 days, for example <c>"12h"</c> or <c>"7d"</c>. Not written: the group's.
	/// <c>Lifetime = null</c> written out: never, even when the group has a lifetime. A send's
	/// <see cref="Notification.Expires"/> overrides it. When it runs out the notifications plugin hides
	/// or deletes it and clears it from the user's devices.
	/// </summary>
	public string? Lifetime { get; set; }

	/// <summary>How pressing it is (<see cref="NotificationPriority"/>). Not written: the group's. A send may override it.</summary>
	public NotificationPriority Priority { get; set; }

	/// <summary>The channels on by default. Not set: the group's.</summary>
	public NotificationChannels Channels { get; set; }

	/// <summary>The channels the user may change. Not set: the group's.</summary>
	public NotificationChannels Configurable { get; set; }

	/// <summary>Channels taken out of <see cref="Configurable"/>: they stay at their default for this notification.</summary>
	public NotificationChannels Locked { get; set; }

	/// <summary>
	/// Position among the notifications of its group in the settings, ascending; ties go in declaration
	/// order. It orders the settings only: the bell lists notifications by time.
	/// </summary>
	public int Order { get; set; }
}
