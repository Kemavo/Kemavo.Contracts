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
/// It overrides the definition's <see cref="NotificationType.Lifetime"/> for this send. The
/// notifications plugin turns it into an absolute UTC date when it receives the notification
/// (<see cref="Notification.ToMessage"/>): a duration counts from then. Dates are UTC, as everywhere in
/// these contracts: a local date is converted, one of unspecified kind is taken as UTC.
/// </remarks>
public readonly struct NotificationExpiry : IEquatable<NotificationExpiry>
{
	private NotificationExpiry(TimeSpan? duration, DateTime? date)
	{
		Duration = duration;
		Date = date;
	}

	/// <summary>The duration, counted from when the notification is received; null when <see cref="Date"/> is set.</summary>
	public TimeSpan? Duration { get; }

	/// <summary>The date, UTC; null when <see cref="Duration"/> is set.</summary>
	public DateTime? Date { get; }

	/// <summary>Runs out <paramref name="duration"/> after the notification is received.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="duration"/> is not positive.</exception>
	public static NotificationExpiry After(TimeSpan duration)
	{
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);
		return new(duration, null);
	}

	/// <summary>Runs out at <paramref name="date"/> (UTC; a local date is converted, an unspecified one taken as UTC).</summary>
	public static NotificationExpiry At(DateTime date) => new(null, date.Kind switch
	{
		DateTimeKind.Utc => date,
		DateTimeKind.Local => date.ToUniversalTime(),
		_ => DateTime.SpecifyKind(date, DateTimeKind.Utc),
	});

	/// <summary><see cref="After"/>.</summary>
	public static implicit operator NotificationExpiry(TimeSpan duration) => After(duration);

	/// <summary><see cref="At"/>.</summary>
	public static implicit operator NotificationExpiry(DateTime date) => At(date);

	/// <summary>The absolute UTC date: <see cref="Date"/>, or <paramref name="receivedAt"/> plus <see cref="Duration"/>.</summary>
	/// <param name="receivedAt">When the notifications plugin received the notification, UTC.</param>
	public DateTime ResolveAt(DateTime receivedAt) => Date ?? receivedAt + Duration.GetValueOrDefault();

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
