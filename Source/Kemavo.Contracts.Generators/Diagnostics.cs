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
			"The notification '{0}' must be declared inside a class marked [NotificationGroup]",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor InvalidDeclaration = new(
			"KN0004",
			"Invalid notification declaration",
			"{0}",
			Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

		public static readonly DiagnosticDescriptor MissingText = new(
			"KN0005",
			"Missing notification text",
			"The {0} of '{1}' is empty; give it an English text (a translation key)",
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
