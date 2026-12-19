namespace Kemavo.Contracts.Notifications;

/// <summary>
/// The rules for names, icons and keys. The source generator applies the same rules at compile time.
/// </summary>
internal static class NotificationKey
{
	/// <summary>
	/// Returns <paramref name="name"/> when it is 1 to <paramref name="maxLength"/> characters of
	/// <c>a-z</c>, <c>0-9</c>, <c>-</c> and <c>_</c>, starting with a letter and ending with a letter
	/// or digit; throws otherwise.
	/// </summary>
	public static string ValidateName(string name, string parameterName, int maxLength = NotificationLimits.Name)
	{
		ArgumentException.ThrowIfNullOrEmpty(name, parameterName);

		if (!IsValidName(name, maxLength))
			throw new ArgumentException($"'{name}' is not valid here: 1 to {maxLength} characters of a-z, 0-9, '-' and '_', starting with a letter and ending with a letter or digit, for example 'observation' or 'opened'.", parameterName);

		return name;
	}

	/// <summary>
	/// Returns <paramref name="key"/> when it is names (see <see cref="ValidateName"/>) joined with dots,
	/// at most 128 characters, for example <c>subscriptions.active</c>; throws otherwise.
	/// </summary>
	public static string ValidateKey(string key, string parameterName)
	{
		ArgumentException.ThrowIfNullOrEmpty(key, parameterName);
		if (key.Length > NotificationLimits.Key)
			throw new ArgumentException($"The key '{key}' is longer than {NotificationLimits.Key} characters.", parameterName);

		foreach (var name in key.Split('.'))
		{
			if (name.Length == 0 || !IsValidName(name, NotificationLimits.Name))
				throw new ArgumentException($"'{key}' is not a key: lower-case names of a-z, 0-9, '-' and '_' joined with dots, for example 'subscriptions.active'.", parameterName);
		}

		return key;
	}

	/// <summary>Joins the parent's key and <paramref name="name"/>; throws when the key is too long.</summary>
	public static string Join(string? parentKey, string name)
	{
		var key = parentKey is null ? name : string.Concat(parentKey, ".", name);
		if (key.Length > NotificationLimits.Key)
			throw new ArgumentException($"The notification key '{key}' is longer than {NotificationLimits.Key} characters.", nameof(name));

		return key;
	}

	/// <summary>Throws when <paramref name="text"/> is blank or longer than <paramref name="maxLength"/>.</summary>
	public static string ValidateText(string text, int maxLength, string parameterName)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(text, parameterName);
		if (text.Length > maxLength)
			throw new ArgumentException($"The {parameterName} is longer than {maxLength} characters.", parameterName);

		return text;
	}

	/// <summary>Null for blank; throws when longer than <paramref name="maxLength"/>.</summary>
	public static string? ValidateOptionalText(string? text, int maxLength, string parameterName)
		=> string.IsNullOrWhiteSpace(text) ? null : ValidateText(text, maxLength, parameterName);

	private static bool IsValidName(string name, int maxLength)
	{
		if (name.Length > maxLength || name[0] is not (>= 'a' and <= 'z') || !IsLetterOrDigit(name[^1]))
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
