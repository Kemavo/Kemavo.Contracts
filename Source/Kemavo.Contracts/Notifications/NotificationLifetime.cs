namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Reads a lifetime: a whole number and a unit, <c>m</c> (minutes), <c>h</c> (hours) or <c>d</c>
/// (days), for example <c>"30m"</c>, <c>"12h"</c>, <c>"7d"</c>; from 1 minute to 365 days. The source
/// generator applies the same rule at compile time (KN0015).
/// </summary>
internal static class NotificationLifetime
{
	/// <summary>The longest lifetime.</summary>
	public static readonly TimeSpan Max = TimeSpan.FromDays(365);

	/// <summary>The lifetime <paramref name="text"/> stands for; null for null or blank.</summary>
	/// <exception cref="ArgumentException">The text is not a valid lifetime.</exception>
	public static TimeSpan? Parse(string? text, string parameterName)
	{
		if (string.IsNullOrWhiteSpace(text))
			return null;

		if (text.Length < 2 || text.Length > 8 || !int.TryParse(text.AsSpan(0, text.Length - 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var amount))
			throw Invalid(text, parameterName);

		TimeSpan lifetime = text[^1] switch
		{
			'm' => TimeSpan.FromMinutes(amount),
			'h' => TimeSpan.FromHours(amount),
			'd' => TimeSpan.FromDays(amount),
			_ => throw Invalid(text, parameterName),
		};

		if (lifetime < TimeSpan.FromMinutes(1) || lifetime > Max)
			throw Invalid(text, parameterName);

		return lifetime;
	}

	private static ArgumentException Invalid(string text, string parameterName)
		=> new($"'{text}' is not a lifetime: a whole number and m, h or d, from 1 minute to 365 days, for example '30m', '12h' or '7d'.", parameterName);
}
