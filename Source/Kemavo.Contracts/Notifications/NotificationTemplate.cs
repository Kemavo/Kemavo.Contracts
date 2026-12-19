namespace Kemavo.Contracts.Notifications;

/// <summary>
/// Reads the named placeholders of a template or a link: <c>{name}</c>, where the name is a C#
/// identifier (a letter or <c>_</c>, then letters, digits or <c>_</c>); <c>{{</c> and <c>}}</c> are
/// literal braces. The source generator applies the same grammar at compile time (KN0010).
/// </summary>
internal static class NotificationTemplate
{
	/// <summary>Adds the placeholder names of <paramref name="text"/> to <paramref name="names"/>, each once, in order of appearance.</summary>
	/// <exception cref="ArgumentException">A brace is not part of a placeholder or an escape, or a name is not an identifier.</exception>
	public static void Placeholders(string text, List<string> names, string parameterName)
	{
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			if (c == '{')
			{
				if (i + 1 < text.Length && text[i + 1] == '{')
				{
					i++;
					continue;
				}

				var end = text.IndexOf('}', i + 1);
				if (end < 0)
					throw Invalid(text, parameterName);

				var name = text.Substring(i + 1, end - i - 1);
				if (!IsIdentifier(name))
					throw Invalid(text, parameterName);
				if (!names.Contains(name))
					names.Add(name);
				i = end;
			}
			else if (c == '}')
			{
				if (i + 1 < text.Length && text[i + 1] == '}')
				{
					i++;
					continue;
				}

				throw Invalid(text, parameterName);
			}
		}
	}

	/// <summary>
	/// Fills the placeholders of a valid <paramref name="link"/> with the URL-encoded values
	/// (<see cref="Uri.EscapeDataString(string)"/>) and turns <c>{{</c> and <c>}}</c> into braces.
	/// </summary>
	/// <exception cref="KeyNotFoundException">A placeholder has no value.</exception>
	public static string RenderLink(string link, IReadOnlyDictionary<string, string> values)
	{
		var sb = new System.Text.StringBuilder(link.Length + 32);
		for (var i = 0; i < link.Length; i++)
		{
			var c = link[i];
			if ((c == '{' || c == '}') && i + 1 < link.Length && link[i + 1] == c)
			{
				sb.Append(c);
				i++;
			}
			else if (c == '{')
			{
				var end = link.IndexOf('}', i + 1);
				sb.Append(Uri.EscapeDataString(values[link.Substring(i + 1, end - i - 1)]));
				i = end;
			}
			else
			{
				sb.Append(c);
			}
		}

		return sb.ToString();
	}

	/// <summary>A C# identifier as the generator accepts it for a placeholder.</summary>
	public static bool IsIdentifier(string name)
	{
		if (name.Length == 0 || !(char.IsAsciiLetter(name[0]) || name[0] == '_'))
			return false;

		foreach (var c in name)
		{
			if (!char.IsAsciiLetterOrDigit(c) && c != '_')
				return false;
		}

		return true;
	}

	/// <summary>Whether <paramref name="link"/> is a relative address: no scheme, not <c>//host</c>, no whitespace.</summary>
	public static bool IsRelativeLink(string link)
	{
		if (link.StartsWith("//", StringComparison.Ordinal) || link.StartsWith('\\'))
			return false;

		foreach (var c in link)
		{
			if (char.IsWhiteSpace(c) || char.IsControl(c))
				return false;
		}

		// An absolute address starts with a scheme: a letter, then letters, digits, '+', '-' or '.',
		// then ':'. A ':' after the first '/', '?', '#' or placeholder is part of a relative path.
		var colon = link.IndexOf(':');
		if (colon <= 0)
			return true;

		var delimiter = link.IndexOfAny(['/', '?', '#', '{']);
		if (delimiter >= 0 && delimiter < colon)
			return true;

		return !IsScheme(link.AsSpan(0, colon));
	}

	private static bool IsScheme(ReadOnlySpan<char> text)
	{
		if (!char.IsAsciiLetter(text[0]))
			return false;

		foreach (var c in text)
		{
			if (!char.IsAsciiLetterOrDigit(c) && c is not ('+' or '-' or '.'))
				return false;
		}

		return true;
	}

	private static ArgumentException Invalid(string text, string parameterName)
		=> new($"'{text}' has a brace that is not a placeholder: write {{name}} with a C# identifier for a value, and {{{{ or }}}} for a literal brace.", parameterName);
}
