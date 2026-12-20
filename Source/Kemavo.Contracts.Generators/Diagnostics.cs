using Microsoft.CodeAnalysis;

namespace Kemavo.Contracts.Generators
{
	/// <summary>The diagnostics of the notifications generator (see AnalyzerReleases.Unshipped.md).</summary>
	internal static class Diagnostics
	{
		private const string Category = "Kemavo.Notifications";

		public static readonly DiagnosticDescriptor InvalidName = new(
			"KN0001",
			"Invalid notification name",
			"'{0}' is not a valid name for a notification group or notification: use 1 to 64 characters of a-z, 0-9, '-' and '_', starting with a letter and ending with a letter or digit, for example 'observation' or 'opened'",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor DuplicateKey = new(
			"KN0002",
			"Duplicate notification key",
			"The key '{0}' is already used by another notification group or notification in this assembly; groups and notifications share one key space",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor OutsideGroup = new(
			"KN0003",
			"Notification outside a group",
			"The notification '{0}' must be declared directly inside a class marked [NotificationGroup]",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor InvalidDeclaration = new(
			"KN0004",
			"Invalid notification declaration",
			"{0}",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor MissingText = new(
			"KN0005",
			"Missing notification text",
			"The {0} of '{1}' is empty; every notification needs a title, a template and a link",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor KeyTooLong = new(
			"KN0006",
			"Notification key too long",
			"The key '{0}' is longer than 128 characters",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor UnknownChannel = new(
			"KN0007",
			"Unknown notification channel",
			"{0} of '{1}' has a flag that is not a NotificationChannels value",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor TooLong = new(
			"KN0008",
			"Notification text too long",
			"The {0} of '{1}' is {2} characters long; the most is {3}",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor DuplicateTopLevelGroup = new(
			"KN0009",
			"Duplicate top-level notification group",
			"The top-level notification group '{0}' is declared by more than one class in this assembly; declare it once (split it across files with partial) and nest the rest in it",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor InvalidPlaceholder = new(
			"KN0010",
			"Invalid placeholder",
			"The {0} of '{1}' has a brace that is not a placeholder: write {{name}} with a C# identifier for a value, and {{{{ or }}}} for a literal brace",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor LinkNotRelative = new(
			"KN0011",
			"Notification link is not relative",
			"The link '{0}' of '{1}' must be a relative path such as 'observations/{{slug}}', without a scheme, a host or whitespace",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor InvalidIcon = new(
			"KN0012",
			"Invalid notification icon",
			"'{0}' is not a valid icon for '{1}': use 1 to 32 characters of a-z, 0-9, '-' and '_', starting with a letter and ending with a letter or digit, for example 'comment'",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor CollapsedPlaceholder = new(
			"KN0013",
			"Collapsed template uses an unknown placeholder",
			"The collapsed template of '{0}' uses {{{1}}}, which the template does not have; it may use the template's placeholders, {{count}} and {{others}}",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor ReservedOthers = new(
			"KN0014",
			"Reserved placeholder",
			"The {0} of '{1}' uses {{{2}}}, which is reserved for the collapsed template; rename the placeholder",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor InvalidLifetime = new(
			"KN0015",
			"Invalid notification lifetime",
			"'{0}' is not a valid lifetime for '{1}': a whole number and m, h or d, from 1 minute to 365 days, for example '30m', '12h' or '7d'",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor UnknownPriority = new(
			"KN0016",
			"Unknown notification priority",
			"{0} is not a NotificationPriority value for '{1}'; use Normal, Low or Urgent",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static DiagnosticDescriptor ById(string id) => id switch
		{
			"KN0001" => InvalidName,
			"KN0002" => DuplicateKey,
			"KN0003" => OutsideGroup,
			"KN0005" => MissingText,
			"KN0006" => KeyTooLong,
			"KN0007" => UnknownChannel,
			_ => InvalidDeclaration,
		};
	}
}
