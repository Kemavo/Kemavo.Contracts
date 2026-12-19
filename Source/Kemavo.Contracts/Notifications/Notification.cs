using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// One notification to send, built with <c>new</c> like an event. Every class marked
/// <see cref="NotificationAttribute"/> derives from it through the source generator, which adds a
/// constructor with one <see cref="string"/> parameter per placeholder of the template and the link:
/// <code>
/// var liked = new ObservationNotifications.Liked(name: "Anna", slug: "gas-1") { Image = anna.AvatarUrl, Extra = "1 reaction" };
/// await notifications.SendAsync(author, liked);
/// </code>
/// </summary>
/// <remarks>
/// <para><b>Values are plain text, never HTML.</b> The template is trusted HTML; the code that displays
/// a notification HTML-encodes every value before it fills a placeholder (the rule of Zonit's
/// <c>TM()</c>), and the link URL-encodes them (<see cref="Link"/>). Values often carry user content (a
/// name, a comment), so pass them raw and never pre-encoded: the encoding is what prevents XSS. Do not
/// translate them either: a name as it is, a word as its translation key, a number formatted invariantly.</para>
/// <para><b>Limits</b> are checked here: a value longer than <see cref="NotificationLimits.Value"/>
/// or an extra line longer than <see cref="NotificationLimits.Extra"/> throws, so shorten user content
/// before sending. Shortening for a small view (a "…" in the bell) is the display's choice.</para>
/// <para>A notification is a value to send, not stored state: the notifications plugin turns it into
/// a serializable <see cref="NotificationMessage"/> (<see cref="ToMessage"/>) and stores its own copies.</para>
/// </remarks>
public abstract class Notification
{
	/// <summary>Builds a notification. Called by the generated constructor.</summary>
	/// <param name="type">Its definition.</param>
	/// <param name="values">The value of each placeholder of <paramref name="type"/>, by name: all of them, no other.</param>
	/// <exception cref="ArgumentNullException">A value is null.</exception>
	/// <exception cref="ArgumentException">A placeholder has no value, a value has no placeholder, or a value is longer than <see cref="NotificationLimits.Value"/>.</exception>
	protected Notification(NotificationType type, IReadOnlyDictionary<string, string> values)
	{
		ArgumentNullException.ThrowIfNull(type);
		ArgumentNullException.ThrowIfNull(values);

		foreach (var (name, value) in values)
		{
			ArgumentNullException.ThrowIfNull(value, name);
			if (value.Length > NotificationLimits.Value)
				throw new ArgumentException($"The value of '{name}' is longer than {NotificationLimits.Value} characters; shorten it.", name);
		}

		if (values.Count != type.Placeholders.Count || !type.Placeholders.All(values.ContainsKey))
			throw new ArgumentException($"'{type.Key}' needs exactly the values {string.Join(", ", type.Placeholders)}.", nameof(values));

		Type = type;
		Values = values;
		Link = type.RenderLink(values);
	}

	/// <summary>Its definition.</summary>
	public NotificationType Type { get; }

	/// <summary>The value of each placeholder, by name: plain text.</summary>
	public IReadOnlyDictionary<string, string> Values { get; }

	/// <summary>
	/// The type's link with the values URL-encoded in, relative to where the site is mounted, for
	/// example <c>posts/gas-1</c>. Collapsing and <see cref="INotifications.WithdrawAsync(Notification, CancellationToken)"/> match on it.
	/// </summary>
	public string Link { get; }

	/// <summary>
	/// The picture next to the text: the avatar of whoever acted, or a photo of the subject;
	/// <see cref="Url.Empty"/> for none. An absolute <c>https</c> address, or a relative one counted from
	/// where the site is mounted. The type's icon is drawn on it as a badge.
	/// </summary>
	public Url Image { get; init; }

	/// <summary>An optional short line under the text, plain text, for example <c>"1 reaction"</c>; at most 64 characters.</summary>
	public string? Extra
	{
		get;
		init
		{
			if (value is not null && value.Length > NotificationLimits.Extra)
				throw new ArgumentException($"The extra line is longer than {NotificationLimits.Extra} characters.", nameof(Extra));
			field = string.IsNullOrWhiteSpace(value) ? null : value;
		}
	}

	/// <summary>When it happened, in UTC; null for now (the notifications plugin sets it).</summary>
	public DateTime? OccurredAt { get; init; }

	/// <summary>The serializable form: the type's key, the values, the image, the extra line and the time.</summary>
	public NotificationMessage ToMessage()
		=> new(Type.Key, Values) { Image = Image, Extra = Extra, OccurredAt = OccurredAt };

	/// <summary>The type's key and the link.</summary>
	public override string ToString() => $"{Type.Key} {Link}";
}
