namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The maximum lengths, in characters. The source generator checks those of the declarations at
/// compile time (KN0001, KN0006, KN0008); <see cref="NotificationMessage"/> checks those of a send
/// when it is created.
/// </summary>
public static class NotificationLimits
{
	/// <summary>The name of one level (a group or a notification), for example <c>opened</c>.</summary>
	public const int Name = 64;

	/// <summary>A full key, for example <c>observation.important.opened</c>.</summary>
	public const int Key = 128;

	/// <summary>A title, shown in the settings.</summary>
	public const int Title = 100;

	/// <summary>A description, shown under the title in the settings.</summary>
	public const int Description = 300;

	/// <summary>A template or a collapsed template, placeholders and HTML included.</summary>
	public const int Template = 500;

	/// <summary>A link template, placeholders included.</summary>
	public const int Link = 200;

	/// <summary>An icon name, for example <c>comment</c>.</summary>
	public const int Icon = 32;

	/// <summary>
	/// One value of a placeholder in a send. A longer one throws when the message is created: shorten
	/// user content (a comment) before sending. A display may shorten further (a "…" in the bell).
	/// </summary>
	public const int Value = 256;

	/// <summary>The extra line of a send, for example <c>"1 reaction"</c>.</summary>
	public const int Extra = 64;
}
