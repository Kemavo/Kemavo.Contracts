namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The rules for the names of groups and notifications. The source generator applies the same
/// rules at compile time (diagnostics KN0001 and KN0006).
/// </summary>
internal static class NotificationKey
{
	/// <summary>Longest name of one level, in characters.</summary>
	public const int MaxNameLength = 64;

	/// <summary>Longest full key, in characters.</summary>
	public const int MaxKeyLength = 128;

	/// <summary>
	/// Returns <paramref name="name"/> when it is 1 to 64 characters of <c>a-z</c>, <c>0-9</c>,
	/// <c>-</c> and <c>_</c>, starting with a letter and ending with a letter or digit; throws otherwise.
	/// </summary>
	public static string ValidateName(string name, string parameterName)
	{
		ArgumentException.ThrowIfNullOrEmpty(name, parameterName);

		if (!IsValidName(name))
			throw new ArgumentException($"'{name}' is not a notification name: 1 to {MaxNameLength} characters of a-z, 0-9, '-' and '_', starting with a letter and ending with a letter or digit, for example 'observation' or 'opened'.", parameterName);

		return name;
	}

	/// <summary>Joins the parent's key and <paramref name="name"/>; throws when the key is longer than 128 characters.</summary>
	public static string Join(string? parentKey, string name)
	{
		var key = parentKey is null ? name : string.Concat(parentKey, ".", name);
		if (key.Length > MaxKeyLength)
			throw new ArgumentException($"The notification key '{key}' is longer than {MaxKeyLength} characters.", nameof(name));

		return key;
	}

	private static bool IsValidName(string name)
	{
		if (name.Length > MaxNameLength || name[0] is not (>= 'a' and <= 'z') || !IsLetterOrDigit(name[^1]))
			return false;

		foreach (var c in name)
		{
			if (!IsLetterOrDigit(c) && c is not ('-' or '_'))
				return false;
		}

		return true;
	}

	private static bool IsLetterOrDigit(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9');
}
