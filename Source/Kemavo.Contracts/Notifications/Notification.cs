using System.Collections.Frozen;
using Zonit.Extensions;

namespace Kemavo.Contracts.Notifications;

/// <summary>
/// One notification to send, built with <c>new</c> like an event. Every class marked
/// <see cref="NotificationAttribute"/> derives from it through the source generator, which adds a
/// constructor with one <see cref="string"/> parameter per placeholder of the template and the link:
/// <code>
/// await notifications.SendAsync(author, new ObservationNotifications.Liked(name: "Anna", observation: "Gas", slug: "gas-1"));
/// </code>
/// Everything optional is an init property: <see cref="Image"/>, <see cref="Extra"/>,
/// <see cref="ActivityId"/>, <see cref="Expires"/>, <see cref="Priority"/> and <see cref="OccurredAt"/>. The methods of
/// <see cref="INotifications"/> take only whom to and what.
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
		Values = values.ToFrozenDictionary(StringComparer.Ordinal);
		Link = type.RenderLink(Values);
		OccurredAt = DateTime.UtcNow;
	}

	/// <summary>Its definition.</summary>
	public NotificationType Type { get; }

	/// <summary>The value of each placeholder, by name: plain text. A frozen copy: changing the dictionary passed in changes nothing.</summary>
	public IReadOnlyDictionary<string, string> Values { get; }

	/// <summary>
	/// The type's link with the values URL-encoded in, relative to where the site is mounted, for
	/// example <c>posts/gas-1</c>. Collapsing matches on it.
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

	/// <summary>
	/// The id of what caused it (the like, the comment, the observation); null for none. The
	/// notifications plugin uses it twice:
	/// <list type="bullet">
	/// <item><b>Once per recipient.</b> A user who already has a notification with this id does not get
	/// another, so sending again (a retried event handler) is harmless.</item>
	/// <item><b>Withdrawal.</b> <see cref="INotifications.WithdrawAsync"/> with this id removes every
	/// notification sent with it, from every recipient: when Anna unlikes, withdraw the like's id. A
	/// notification sent without an id cannot be withdrawn.</item>
	/// </list>
	/// Use the id the cause already has (a like's id, a comment's id). Ids are random GUIDs (122 random
	/// bits), so two causes never share one by accident.
	/// </summary>
	public Guid? ActivityId { get; init; }

	/// <summary>
	/// When this notification runs out, after a duration or at a date:
	/// <c>Expires = TimeSpan.FromDays(3)</c> or <c>Expires = sale.EndsAt</c>. Null: the definition's
	/// <see cref="NotificationType.Lifetime"/> applies, and with none it never runs out. When it runs out
	/// the notifications plugin hides or deletes it and clears it from the user's devices.
	/// </summary>
	public NotificationExpiry? Expires
	{
		get;
		init => field = value is { Duration: null, Date: null } ? null : value;
	}

	/// <summary>
	/// How pressing this one is; null: the definition's <see cref="NotificationType.Priority"/>. Set it
	/// when one send differs from the rest of its type, for example a reminder on the last day.
	/// </summary>
	public NotificationPriority? Priority
	{
		get;
		init => field = NotificationRules.ValidPriority(value, nameof(Priority));
	}

	/// <summary>
	/// When it happened, UTC: now, when the notification was created, unless set. A past time backdates
	/// it (an event handled from a queue, an import), so the bell orders and dates it by the real time;
	/// a future time schedules it: the notifications plugin shows it from then. A local time is
	/// converted, one of unspecified kind is taken as UTC. A duration in <see cref="Expires"/> counts from it.
	/// </summary>
	public DateTime OccurredAt
	{
		get;
		init => field = NotificationTime.ToUtc(value);
	}

	/// <summary>
	/// The serializable form: the type's key, the values and the optional parts, with <see cref="Expires"/>
	/// turned into an absolute date.
	/// </summary>
	/// <exception cref="ArgumentOutOfRangeException">The expiry date is more than 365 days after <see cref="OccurredAt"/>.</exception>
	public NotificationMessage ToMessage()
		=> new(Type.Key, Values, OccurredAt)
		{
			Image = Image,
			Extra = Extra,
			ActivityId = ActivityId,
			ExpiresAt = Expires?.ResolveAt(OccurredAt),
			Priority = Priority ?? Type.Priority,
		};

	/// <summary>The type's key and the link.</summary>
	public override string ToString() => $"{Type.Key} {Link}";
}
