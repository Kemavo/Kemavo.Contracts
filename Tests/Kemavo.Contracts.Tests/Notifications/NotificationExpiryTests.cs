using Kemavo.Contracts.Notifications;

namespace Kemavo.Contracts.Tests.Notifications;

public sealed class NotificationExpiryTests
{
	private static readonly DateTime ReceivedAt = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

	[Fact]
	public void A_duration_converts_implicitly_and_counts_from_receipt()
	{
		NotificationExpiry expiry = TimeSpan.FromDays(3);

		Assert.Equal(TimeSpan.FromDays(3), expiry.Duration);
		Assert.Null(expiry.Date);
		Assert.Equal(ReceivedAt.AddDays(3), expiry.ResolveAt(ReceivedAt));
	}

	[Fact]
	public void A_date_converts_implicitly_and_is_used_as_it_is()
	{
		var endOfSale = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);
		NotificationExpiry expiry = endOfSale;

		Assert.Equal(endOfSale, expiry.Date);
		Assert.Null(expiry.Duration);
		Assert.Equal(endOfSale, expiry.ResolveAt(ReceivedAt));
	}

	[Fact]
	public void Dates_are_utc()
	{
		var local = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Local);
		var unspecified = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Unspecified);

		Assert.Equal(local.ToUniversalTime(), NotificationExpiry.At(local).Date);
		Assert.Equal(DateTimeKind.Utc, NotificationExpiry.At(unspecified).Date!.Value.Kind);
		Assert.Equal(unspecified.Ticks, NotificationExpiry.At(unspecified).Date!.Value.Ticks);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	[InlineData(365 * 24 * 60 + 1)]
	public void A_duration_is_positive_and_at_most_365_days(int minutes)
		=> Assert.Throws<ArgumentOutOfRangeException>(() => NotificationExpiry.After(TimeSpan.FromMinutes(minutes)));

	[Fact]
	public void A_duration_of_365_days_is_accepted()
		=> Assert.Equal(ReceivedAt.AddDays(365), ((NotificationExpiry)TimeSpan.FromDays(365)).ResolveAt(ReceivedAt));

	[Fact]
	public void A_date_is_at_most_365_days_after_the_time_and_may_be_past()
	{
		Assert.Equal(ReceivedAt.AddDays(365), ((NotificationExpiry)ReceivedAt.AddDays(365)).ResolveAt(ReceivedAt));
		Assert.Throws<ArgumentOutOfRangeException>(() => ((NotificationExpiry)ReceivedAt.AddDays(365).AddSeconds(1)).ResolveAt(ReceivedAt));
		Assert.Equal(ReceivedAt.AddHours(-1), ((NotificationExpiry)ReceivedAt.AddHours(-1)).ResolveAt(ReceivedAt));
	}

	[Fact]
	public void Equality_and_text()
	{
		Assert.Equal(NotificationExpiry.After(TimeSpan.FromHours(1)), (NotificationExpiry)TimeSpan.FromHours(1));
		Assert.NotEqual(NotificationExpiry.After(TimeSpan.FromHours(1)), (NotificationExpiry)ReceivedAt);
		Assert.Equal("after 01:00:00", NotificationExpiry.After(TimeSpan.FromHours(1)).ToString());
		Assert.StartsWith("at 2026-12-19T10:00:00", ((NotificationExpiry)ReceivedAt).ToString(), StringComparison.Ordinal);
	}
}
