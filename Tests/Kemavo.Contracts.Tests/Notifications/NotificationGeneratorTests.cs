using System.Collections.Immutable;
using Kemavo.Contracts.Generators;
using Kemavo.Contracts.Notifications;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Kemavo.Contracts.Tests.Notifications;

/// <summary>Runs the generator on source text and checks what it reports and writes.</summary>
public sealed class NotificationGeneratorTests
{
	private const string Usings = "using Kemavo.Contracts.Notifications;\nnamespace Plugin;\n";

	[Fact]
	public void Valid_declarations_compile_with_no_diagnostics_into_definitions_a_catalog_and_a_registration()
	{
		var result = Run(Usings + """
			[NotificationGroup("observation", "Observations", Description = "Market observations")]
			public static partial class ObservationNotifications
			{
				[NotificationGroup("important", "Important events")]
				public static partial class Important
				{
					[Notification("opened", "Observation opened", "Observation {0} was {1}", Locked = NotificationChannels.Push)]
					public static partial NotificationType Opened { get; }
				}
			}
			""");

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
		Assert.Equal(
			["NotificationCatalog.g.cs", "NotificationRegistration.g.cs", "Plugin.ObservationNotifications.Important.g.cs", "Plugin.ObservationNotifications.g.cs"],
			result.HintNames.Order(StringComparer.Ordinal));
		Assert.Contains("parent: global::Plugin.ObservationNotifications.Group", result.Source("Plugin.ObservationNotifications.Important.g.cs"));
		Assert.Contains("locked: global::Kemavo.Contracts.Notifications.NotificationChannels.Push", result.Source("Plugin.ObservationNotifications.Important.g.cs"));
	}

	[Fact]
	public void Nothing_is_written_without_declarations()
	{
		var result = Run(Usings + "public static class Nothing { }");

		Assert.Empty(result.HintNames);
		Assert.Empty(result.GeneratorDiagnostics);
	}

	[Fact]
	public void Without_dependency_injection_there_is_no_registration_but_the_catalog_remains()
	{
		var result = Run(Usings + """
			[NotificationGroup("a", "A")]
			public static partial class A
			{
				[Notification("b", "B", "B")]
				public static partial NotificationType B { get; }
			}
			""", withDependencyInjection: false);

		Assert.Empty(result.CompilationErrors);
		Assert.Contains("NotificationCatalog.g.cs", result.HintNames);
		Assert.DoesNotContain("NotificationRegistration.g.cs", result.HintNames);
	}

	[Theory]
	[InlineData("Observation")]
	[InlineData("observation.important")]
	[InlineData("1st")]
	[InlineData("opened-")]
	[InlineData("")]
	public void KN0001_an_invalid_name(string name)
	{
		var result = Run(Usings + $$"""
			[NotificationGroup("{{name}}", "Title")]
			public static partial class A { }
			""");

		Assert.Contains("KN0001", result.Ids);
	}

	[Fact]
	public void KN0002_two_groups_with_the_same_key()
	{
		var result = Run(Usings + """
			[NotificationGroup("same", "One")] public static partial class One { }
			[NotificationGroup("same", "Two")] public static partial class Two { }
			""");

		Assert.Equal(["KN0002"], result.Ids);
	}

	[Fact]
	public void KN0002_a_notification_with_the_key_of_a_group()
	{
		var result = Run(Usings + """
			[NotificationGroup("a", "A")]
			public static partial class A
			{
				[NotificationGroup("b", "B")] public static partial class B { }

				[Notification("b", "B", "B")]
				public static partial NotificationType Bee { get; }
			}
			""");

		Assert.Equal(["KN0002"], result.Ids);
	}

	[Fact]
	public void KN0003_a_notification_outside_a_group()
	{
		var result = Run(Usings + """
			public static partial class Plain
			{
				[Notification("orphan", "Orphan", "Orphan")]
				public static partial NotificationType Orphan { get; }
			}
			""");

		Assert.Contains("KN0003", result.Ids);
	}

	[Theory]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public partial class A { }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static class A { }")]
	[InlineData("public static class Outer { [NotificationGroup(\"a\", \"A\")] public static partial class A { } }")]
	[InlineData("public static partial class Outer { [NotificationGroup(\"a\", \"A\")] private static partial class A { } }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", \"B\")] public static NotificationType B { get; } = null!; }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", \"B\")] public static partial string B { get; } }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", \"B\")] public static partial NotificationType B { get; set; } }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", \"B\")] private static partial NotificationType B { get; } }")]
	public void KN0004_a_declaration_the_generator_cannot_complete(string declaration)
	{
		var result = Run(Usings + declaration);

		Assert.Contains("KN0004", result.Ids);
	}

	[Theory]
	[InlineData("[NotificationGroup(\"a\", \" \")] public static partial class A { }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", \"\")] public static partial NotificationType B { get; } }")]
	public void KN0005_an_empty_title_or_template(string declaration)
		=> Assert.Equal(["KN0005"], Run(Usings + declaration).Ids);

	[Fact]
	public void KN0006_a_key_longer_than_128_characters()
	{
		var result = Run(Usings + $$"""
			[NotificationGroup("{{new string('a', 64)}}", "A")]
			public static partial class A
			{
				[NotificationGroup("{{new string('b', 64)}}", "B")]
				public static partial class B { }
			}
			""");

		Assert.Equal(["KN0006"], result.Ids);
	}

	[Fact]
	public void KN0007_an_unknown_channel_flag()
	{
		var result = Run(Usings + """
			[NotificationGroup("a", "A", Channels = (NotificationChannels)8)]
			public static partial class A { }
			""");

		Assert.Equal(["KN0007"], result.Ids);
	}

	// ------------------------------------------------------------ harness

	private sealed record Result(ImmutableArray<Diagnostic> GeneratorDiagnostics, ImmutableArray<Diagnostic> CompilationErrors, GeneratorRunResult Run)
	{
		public string[] Ids => [.. GeneratorDiagnostics.Select(d => d.Id).Distinct()];

		public IEnumerable<string> HintNames => Run.GeneratedSources.Select(s => s.HintName);

		public string Source(string hintName) => Run.GeneratedSources.Single(s => s.HintName == hintName).SourceText.ToString();
	}

	private static Result Run(string source, bool withDependencyInjection = true)
	{
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Where(path => withDependencyInjection || !Path.GetFileName(path).StartsWith("Microsoft.Extensions.DependencyInjection", StringComparison.Ordinal))
			.Append(typeof(NotificationType).Assembly.Location)
			.Append(typeof(Zonit.Extensions.Owner).Assembly.Location)
			.Distinct()
			.Select(path => MetadataReference.CreateFromFile(path));

		var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
		var compilation = CSharpCompilation.Create(
			"Plugin",
			[CSharpSyntaxTree.ParseText(source, parseOptions, path: "Plugin.cs")],
			references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		var driver = CSharpGeneratorDriver.Create([new NotificationGenerator().AsSourceGenerator()], parseOptions: parseOptions)
			.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics);

		var errors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToImmutableArray();
		return new Result(generatorDiagnostics, errors, driver.GetRunResult().Results.Single());
	}
}
