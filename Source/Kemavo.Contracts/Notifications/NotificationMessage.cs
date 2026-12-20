using System.Collections.Frozen;
using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The serializable form of a <see cref="Notification"/> (<see cref="Notification.ToMessage"/>): which
/// type, the value of each placeholder, and the optional parts of its display. The notifications
/// plugin stores or queues it; a notifications service in another process can take it as it is.
/// </summary>
/// <remarks>
/// <para>It holds the type's key, not the <see cref="NotificationType"/>, and plain values. Look the
/// type up with <see cref="NotificationCatalog.FindType"/> and check the values against its
/// <see cref="NotificationType.Placeholders"/> before using a message that came from outside.</para>
/// <para><b>The display</b> follows the usual shape of a notification: <see cref="Image"/> (an avatar
/// or a photo) with the type's icon as a badge on it, the text (the type's template filled with the
/// values), the time (<see cref="OccurredAt"/>) and an optional <see cref="Extra"/> line.</para>
/// <para><b>Values are plain text, never HTML.</b> The template is trusted HTML; the code that
/// displays a notification HTML-encodes every value before it fills a placeholder (the rule of
/// Zonit's <c>TM()</c>), and URL-encodes the values of the link. Values often carry user content (a
/// name, a comment), so pass them raw and never pre-encoded: the encoding is what prevents XSS.
/// Values are not translated either: pass a name as it is, a word as its translation key, a number
/// formatted invariantly.</para>
/// </remarks>
public sealed record NotificationMessage
{
	/// <summary>Creates a message. Normally made by <see cref="Notification.ToMessage"/> or by deserialization.</summary>
	/// <param name="type">The key of the notification type, for example <c>observation.important.opened</c>.</param>
	/// <param name="values">The value of each placeholder, by name; copied.</param>
	/// <param name="occurredAt">When it happened, UTC (a local time is converted, an unspecified one taken as UTC).</param>
	/// <exception cref="ArgumentException">The key is blank, a name is not an identifier, or a value is longer than <see cref="NotificationLimits.Value"/>.</exception>
	/// <exception cref="ArgumentNullException">A value is null.</exception>
	public NotificationMessage(string type, IReadOnlyDictionary<string, string> values, DateTime occurredAt)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(type);
		ArgumentNullException.ThrowIfNull(values);

		foreach (var (name, value) in values)
		{
			if (!NotificationTemplate.IsIdentifier(name))
				throw new ArgumentException($"'{name}' is not a placeholder name.", nameof(values));
			ArgumentNullException.ThrowIfNull(value, name);
			if (value.Length > NotificationLimits.Value)
				throw new ArgumentException($"The value of '{name}' is longer than {NotificationLimits.Value} characters; shorten it.", nameof(values));
		}

		Type = type;
		Values = values.ToFrozenDictionary(StringComparer.Ordinal);
		OccurredAt = NotificationTime.ToUtc(occurredAt);
	}

	/// <summary>The key of the notification type, for example <c>observation.important.opened</c>.</summary>
	public string Type { get; }

	/// <summary>
	/// The value of each placeholder, by name (a frozen copy): plain text, at most 256 characters each. A longer value
	/// throws here: shorten it before sending. Shortening for a small view (a "…" in the bell while the
	/// full page shows everything) is the display's choice.
	/// </summary>
	public IReadOnlyDictionary<string, string> Values { get; }

	/// <summary>
	/// The picture next to the text: the avatar of whoever acted, or a photo of the subject;
	/// <see cref="Url.Empty"/> for none. An absolute <c>https</c> address, or a relative one counted
	/// from where the site is mounted.
	/// </summary>
	public Url Image { get; init; }

	/// <summary>
	/// An optional short line under the text, plain text, for example <c>"1 reaction"</c>; null for none.
	/// At most 64 characters.
	/// </summary>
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

	/// <summary>The id of what caused it; null for none. See <see cref="Notification.ActivityId"/>.</summary>
	public Guid? ActivityId { get; init; }

	/// <summary>When it runs out, UTC (<see cref="Notification.Expires"/> made absolute); null: the definition's lifetime applies.</summary>
	public DateTime? ExpiresAt { get; init; }

	/// <summary>How pressing it is: the send's <see cref="Notification.Priority"/>, else the type's.</summary>
	public NotificationPriority Priority { get; init; }

	/// <summary>When it happened, UTC; a future time schedules it. See <see cref="Notification.OccurredAt"/>.</summary>
	public DateTime OccurredAt { get; }
}
