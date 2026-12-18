namespace Kemavo.Contracts.Notifications;

/// <summary>Checks the keys of <see cref="NotificationGroup"/> and <see cref="NotificationType"/>.</summary>
internal static class NotificationKey
{
	/// <summary>Longest key, in characters.</summary>
	public const int MaxLength = 128;

	/// <summary>
	/// Returns <paramref name="key"/> when it is 1 to 128 characters of <c>a-z</c>, <c>0-9</c>,
	/// <c>.</c>, <c>-</c> and <c>_</c> that starts and ends with a letter or digit; throws otherwise.
	/// </summary>
	public static string Validate(string key, string parameterName)
	{
		ArgumentException.ThrowIfNullOrEmpty(key, parameterName);

		if (key.Length > MaxLength || !IsLetterOrDigit(key[0]) || !IsLetterOrDigit(key[^1]))
			throw Invalid(key, parameterName);

		foreach (var c in key)
		{
			if (!IsLetterOrDigit(c) && c is not ('.' or '-' or '_'))
				throw Invalid(key, parameterName);
		}

		return key;
	}

	private static bool IsLetterOrDigit(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9');

	private static ArgumentException Invalid(string key, string parameterName)
		=> new($"'{key}' is not a notification key: 1 to {MaxLength} characters of a-z, 0-9, '.', '-' and '_', starting and ending with a letter or digit, for example 'observations.opened'.", parameterName);
}
