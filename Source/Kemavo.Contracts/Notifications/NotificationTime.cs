namespace Kemavo.Contracts.Notifications;

/// <summary>Times in these contracts are UTC: a local time is converted, one of unspecified kind is taken as UTC.</summary>
internal static class NotificationTime
{
	public static DateTime ToUtc(DateTime value) => value.Kind switch
	{
		DateTimeKind.Utc => value,
		DateTimeKind.Local => value.ToUniversalTime(),
		_ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
	};
}
