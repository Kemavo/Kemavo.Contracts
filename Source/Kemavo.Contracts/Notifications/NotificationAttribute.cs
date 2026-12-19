namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Declares a notification: a <c>static partial class</c> directly inside a
/// <see cref="NotificationGroupAttribute">notification group</see>. The source generator adds to it
/// the <c>Key</c> constant, the <c>Type</c> property (the <see cref="NotificationType"/>) and a
/// <c>Create</c> method with one required <see cref="string"/> parameter per placeholder of
/// <see cref="Template"/> and <see cref="Link"/>, so a missing or extra value does not compile.
/// </summary>
/// <remarks>
/// <code>
/// [Notification("commented", "New comment", Icon = "comment", Order = 1,
///     Template = "&lt;b&gt;{author}&lt;/b&gt; commented on {observation}: {excerpt}",
///     Link = "observations/{slug}#comment-{commentId}")]
/// public static partial class Commented;
///
/// // generated: Commented.Create(string author, string observation, string excerpt, string slug, string commentId)
/// await notifications.SendAsync(Commented.Create(author: "Anna", observation: "Gas", excerpt: "Nice", slug: "gas-1", commentId: "42"), owner);
/// </code>
/// <para><b>Placeholders</b> are <c>{name}</c> with a C# identifier; <c>{{</c> and <c>}}</c> are
/// literal braces. A name used in both the template and the link is one parameter.</para>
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
/// <para><see cref="Channels"/>, <see cref="Configurable"/> and <see cref="Locked"/> work as on
/// <see cref="NotificationGroupAttribute"/>.</para>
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
	/// <c>"&lt;b&gt;{name}&lt;/b&gt; liked your post"</c>. It may use the template's placeholders and
	/// <c>{others}</c>, which the notifications plugin fills with the number of the others; a template or
	/// link cannot use <c>{others}</c>. At most 500 characters. Not set: this type is never collapsed.
	/// </summary>
	/// <remarks>
	/// Collapsing itself (whether, within which time window, when it is written or read) is the
	/// notifications plugin's choice. Two notifications may be collapsed only when they have the same
	/// type, the same receiving user and the same rendered link.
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
