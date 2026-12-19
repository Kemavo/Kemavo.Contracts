namespace Kemavo.Contracts.Notifications;

/// <summary>
/// When one sent notification runs out: after a duration, or at a date. Set it on
/// <see cref="Notification.Expires"/> either way; both convert implicitly:
/// <code>
/// new SaleNotifications.Started(name: "Winter sale", slug: "winter") { Expires = TimeSpan.FromDays(3) }
/// new SaleNotifications.Started(name: "Winter sale", slug: "winter") { Expires = sale.EndsAt }
/// </code>
/// </summary>
/// <remarks>
/// <para>It overrides the definition's <see cref="NotificationType.Lifetime"/> for this send and is
/// turned into an absolute UTC date with <see cref="Notification.ToMessage"/>: a duration counts from
/// <see cref="Notification.OccurredAt"/>.</para>
/// <para>Limits: a duration is positive and at most 365 days, like a definition's lifetime; a date is at
/// most 365 days after <see cref="Notification.OccurredAt"/>. A date in the past means "already
/// expired": the notifications plugin drops the notification. Dates are UTC, as everywhere in these
/// contracts: a local date is converted, one of unspecified kind is taken as UTC.</para>
/// </remarks>
public readonly struct NotificationExpiry : IEquatable<NotificationExpiry>
{
	private NotificationExpiry(TimeSpan? duration, DateTime? date)
	{
		Duration = duration;
		Date = date;
	}

	/// <summary>The longest duration, and the furthest a date may be after the notification's time: 365 days.</summary>
	public static readonly TimeSpan Max = TimeSpan.FromDays(365);

	/// <summary>The duration, counted from <see cref="Notification.OccurredAt"/>; null when <see cref="Date"/> is set.</summary>
	public TimeSpan? Duration { get; }

	/// <summary>The date, UTC; null when <see cref="Duration"/> is set.</summary>
	public DateTime? Date { get; }

	/// <summary>Runs out <paramref name="duration"/> after <see cref="Notification.OccurredAt"/>.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> is not positive, or longer than 365 days.</exception>
	public static NotificationExpiry After(TimeSpan duration)
	{
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(duration, Max);
		return new(duration, null);
	}

	/// <summary>Runs out at <paramref name="date"/> (UTC; a local date is converted, an unspecified one taken as UTC).</summary>
	public static NotificationExpiry At(DateTime date) => new(null, NotificationTime.ToUtc(date));

	/// <summary><see cref="After"/>.</summary>
	public static implicit operator NotificationExpiry(TimeSpan duration) => After(duration);

	/// <summary><see cref="At"/>.</summary>
	public static implicit operator NotificationExpiry(DateTime date) => At(date);

	/// <summary>The absolute UTC date: <see cref="Date"/>, or <paramref name="occurredAt"/> plus <see cref="Duration"/>.</summary>
	/// <param name="occurredAt">The notification's <see cref="Notification.OccurredAt"/>.</param>
	/// <exception cref="ArgumentOutOfRangeException"><see cref="Date"/> is more than 365 days after <paramref name="occurredAt"/>.</exception>
	public DateTime ResolveAt(DateTime occurredAt)
	{
		occurredAt = NotificationTime.ToUtc(occurredAt);
		if (Date is not { } date)
			return occurredAt + Duration.GetValueOrDefault();

		if (date - occurredAt > Max)
			throw new ArgumentOutOfRangeException(nameof(occurredAt), date, $"The expiry date is more than {Max.Days} days after the notification's time.");

		return date;
	}

	/// <inheritdoc />
	public bool Equals(NotificationExpiry other) => Duration == other.Duration && Date == other.Date;

	/// <inheritdoc />
	public override bool Equals(object? obj) => obj is NotificationExpiry other && Equals(other);

	/// <inheritdoc />
	public override int GetHashCode() => HashCode.Combine(Duration, Date);

	/// <summary>Whether both are the same duration or the same date.</summary>
	public static bool operator ==(NotificationExpiry left, NotificationExpiry right) => left.Equals(right);

	/// <summary>Whether they differ.</summary>
	public static bool operator !=(NotificationExpiry left, NotificationExpiry right) => !left.Equals(right);

	/// <summary><c>after 3.00:00:00</c> or <c>at 2026-12-24T00:00:00.0000000Z</c>.</summary>
	public override string ToString() => Date is { } date ? $"at {date:O}" : $"after {Duration}";
}
