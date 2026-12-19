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

	private const string Valid = """
		[NotificationGroup("observation", "Observations", Description = "Market observations")]
		public static partial class ObservationNotifications
		{
			[NotificationGroup("important", "Important events")]
			public static partial class Important
			{
				[Notification("opened", "Observation opened", Icon = "eye", Locked = NotificationChannels.Push,
					Template = "Observation <b>{name}</b> was {state}", Link = "observations/{slug}")]
				public static partial class Opened;
			}
		}
		""";

	[Fact]
	public void Valid_declarations_compile_with_no_diagnostics_into_definitions_a_catalog_and_a_registration()
	{
		var result = Run(Usings + Valid);

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
		Assert.Equal(
			["NotificationCatalog.g.cs", "NotificationRegistration.g.cs", "Plugin.ObservationNotifications.Important.g.cs", "Plugin.ObservationNotifications.g.cs"],
			result.HintNames.Order(StringComparer.Ordinal));
		var important = result.Source("Plugin.ObservationNotifications.Important.g.cs");
		Assert.Contains("parent: global::Plugin.ObservationNotifications.Group", important);
		Assert.Contains("public static global::Kemavo.Contracts.Notifications.NotificationMessage Create(string name, string state, string slug)", important);
	}

	[Fact]
	public void A_send_with_all_values_compiles()
		=> Assert.Empty(Run(Usings + Valid + """
			public static class Sender
			{
				public static NotificationMessage M() => ObservationNotifications.Important.Opened.Create(name: "Gas", state: "opened", slug: "gas-1");
			}
			""").CompilationErrors);

	[Theory]
	[InlineData("Create(name: \"Gas\", state: \"opened\")", "CS7036")]                                  // a value missing
	[InlineData("Create(name: \"Gas\", state: \"opened\", slug: \"g\", extra: \"x\")", "CS1739")]      // a value too many
	[InlineData("Create(name: \"Gas\", status: \"opened\", slug: \"g\")", "CS1739")]                   // a wrong name
	public void A_missing_extra_or_misnamed_value_does_not_compile(string call, string error)
	{
		var result = Run(Usings + Valid + $$"""
			public static class Sender
			{
				public static NotificationMessage M() => ObservationNotifications.Important.Opened.{{call}};
			}
			""");

		Assert.Contains(error, result.CompilationErrors.Select(e => e.Id));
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
		var result = Run(Usings + Valid, withDependencyInjection: false);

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
		=> Assert.Contains("KN0001", Run(Usings + $$"""[NotificationGroup("{{name}}", "Title")] public static partial class A { }""").Ids);

	[Fact]
	public void KN0002_two_nested_groups_with_the_same_key()
		=> Assert.Equal(["KN0002"], Run(Usings + """
			[NotificationGroup("a", "A")]
			public static partial class A
			{
				[NotificationGroup("same", "One")] public static partial class One { }
				[NotificationGroup("same", "Two")] public static partial class Two { }
			}
			""").Ids);

	[Fact]
	public void KN0002_a_notification_with_the_key_of_a_group()
		=> Assert.Equal(["KN0002"], Run(Usings + """
			[NotificationGroup("a", "A")]
			public static partial class A
			{
				[NotificationGroup("b", "B")] public static partial class B { }

				[Notification("b", "B", Template = "B", Link = "b")]
				public static partial class Bee;
			}
			""").Ids);

	[Fact]
	public void KN0003_a_notification_outside_a_group()
		=> Assert.Contains("KN0003", Run(Usings + """
			public static partial class Plain
			{
				[Notification("orphan", "Orphan", Template = "Orphan", Link = "orphan")]
				public static partial class Orphan;
			}
			""").Ids);

	[Theory]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public partial class A { }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static class A { }")]
	[InlineData("public static class Outer { [NotificationGroup(\"a\", \"A\")] public static partial class A { } }")]
	[InlineData("public static partial class Outer { [NotificationGroup(\"a\", \"A\")] private static partial class A { } }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Template = \"B\", Link = \"b\")] public partial class B; }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Template = \"B\", Link = \"b\")] public static class B; }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Template = \"B\", Link = \"b\")] private static partial class B; }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Template = \"B\", Link = \"b\")] public static partial class B { [NotificationGroup(\"c\", \"C\")] public static partial class C { } } }")]
	public void KN0004_a_declaration_the_generator_cannot_complete(string declaration)
		=> Assert.Contains("KN0004", Run(Usings + declaration).Ids);

	[Theory]
	[InlineData("Title = \" \"", "[NotificationGroup(\"a\", \" \")] public static partial class A { }")]
	[InlineData("no template", "[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Link = \"b\")] public static partial class B; }")]
	[InlineData("no link", "[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Template = \"B\")] public static partial class B; }")]
	public void KN0005_a_missing_title_template_or_link(string _, string declaration)
		=> Assert.Equal(["KN0005"], Run(Usings + declaration).Ids);

	[Fact]
	public void KN0006_a_key_longer_than_128_characters()
		=> Assert.Equal(["KN0006"], Run(Usings + $$"""
			[NotificationGroup("{{new string('a', 64)}}", "A")]
			public static partial class A
			{
				[NotificationGroup("{{new string('b', 64)}}", "B")]
				public static partial class B { }
			}
			""").Ids);

	[Fact]
	public void KN0007_an_unknown_channel_flag()
		=> Assert.Equal(["KN0007"], Run(Usings + """[NotificationGroup("a", "A", Channels = (NotificationChannels)8)] public static partial class A { }""").Ids);

	[Theory]
	[InlineData("title", 101)]
	[InlineData("description", 301)]
	[InlineData("template", 501)]
	[InlineData("link", 201)]
	public void KN0008_a_text_longer_than_its_limit(string what, int length)
	{
		var text = new string('x', length);
		var attribute = what switch
		{
			"title" => $"""[Notification("b", "{text}", Template = "B", Link = "b")]""",
			"description" => $"""[Notification("b", "B", Description = "{text}", Template = "B", Link = "b")]""",
			"template" => $"""[Notification("b", "B", Template = "{text}", Link = "b")]""",
			_ => $"""[Notification("b", "B", Template = "B", Link = "{text}")]""",
		};

		var result = Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { {{attribute}} public static partial class B; }""");

		Assert.Equal(["KN0008"], result.Ids);
		Assert.Contains(what, result.GeneratorDiagnostics.Single().GetMessage());
	}

	[Fact]
	public void Texts_at_their_limit_are_accepted()
	{
		var result = Run(Usings + $$"""
			[NotificationGroup("a", "{{new string('t', NotificationLimits.Title)}}", Description = "{{new string('d', NotificationLimits.Description)}}")]
			public static partial class A
			{
				[Notification("b", "B", Icon = "{{new string('i', NotificationLimits.Icon)}}", Template = "{{new string('t', NotificationLimits.Template)}}", Link = "{{new string('l', NotificationLimits.Link)}}")]
				public static partial class B;
			}
			""");

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
	}

	[Fact]
	public void KN0009_the_same_top_level_group_declared_by_two_classes()
		=> Assert.Equal(["KN0009"], Run(Usings + """
			[NotificationGroup("observation", "One")] public static partial class One { }
			[NotificationGroup("observation", "Two")] public static partial class Two { }
			""").Ids);

	[Fact]
	public void One_top_level_group_may_span_several_partial_files()
	{
		var result = Run(Usings + """
			[NotificationGroup("observation", "Observations")]
			public static partial class ObservationNotifications { }

			public static partial class ObservationNotifications
			{
				[Notification("opened", "Opened", Template = "Opened", Link = "o")]
				public static partial class Opened;
			}
			""");

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
	}

	[Theory]
	[InlineData("Template = \"Observation {0}\", Link = \"o\"")]
	[InlineData("Template = \"Observation {name\", Link = \"o\"")]
	[InlineData("Template = \"Observation }\", Link = \"o\"")]
	[InlineData("Template = \"O\", Link = \"o/{sl-ug}\"")]
	public void KN0010_an_invalid_placeholder(string parts)
		=> Assert.Equal(["KN0010"], Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", {{parts}})] public static partial class B; }""").Ids);

	[Theory]
	[InlineData("https://example.com/o")]
	[InlineData("//example.com/o")]
	[InlineData("javascript:alert(1)")]
	[InlineData("o/{slug} x")]
	public void KN0011_a_link_that_is_not_relative(string link)
		=> Assert.Equal(["KN0011"], Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", Template = "B", Link = "{{link}}")] public static partial class B; }""").Ids);

	[Theory]
	[InlineData("Comment")]
	[InlineData("comment!")]
	[InlineData("a23456789012345678901234567890123")]
	public void KN0012_an_invalid_icon(string icon)
		=> Assert.Equal(["KN0012"], Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", Icon = "{{icon}}", Template = "B", Link = "b")] public static partial class B; }""").Ids);

	[Fact]
	public void A_collapsible_notification_compiles_and_others_is_not_a_parameter()
	{
		var result = Run(Usings + """
			[NotificationGroup("a", "A")]
			public static partial class A
			{
				[Notification("liked", "Liked", Template = "<b>{name}</b> liked your post", Collapsed = "<b>{name}</b> and {others} others liked your post", Link = "posts/{slug}")]
				public static partial class Liked;
			}
			""");

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
		Assert.Contains("Create(string name, string slug)", result.Source("Plugin.A.g.cs"));
		Assert.Contains("collapsed: \"<b>{name}</b> and {others} others liked your post\"", result.Source("Plugin.A.g.cs"));
	}

	[Theory]
	[InlineData("{name} and {others} others liked {slug}", "slug")]
	[InlineData("{name} and {others} others liked {post}", "post")]
	public void KN0013_a_collapsed_template_with_a_placeholder_the_template_does_not_have(string collapsed, string placeholder)
	{
		var result = Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", Template = "{name} liked it", Collapsed = "{{collapsed}}", Link = "posts/{slug}")] public static partial class B; }""");

		Assert.Equal(["KN0013"], result.Ids);
		Assert.Contains("{" + placeholder + "}", result.GeneratorDiagnostics.Single().GetMessage());
	}

	[Theory]
	[InlineData("Template = \"{others} liked it\", Link = \"posts\"", "template")]
	[InlineData("Template = \"liked\", Link = \"posts/{others}\"", "link")]
	public void KN0014_others_in_a_template_or_link(string parts, string where)
	{
		var result = Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", {{parts}})] public static partial class B; }""");

		Assert.Equal(["KN0014"], result.Ids);
		Assert.Contains(where, result.GeneratorDiagnostics.Single().GetMessage());
	}

	[Fact]
	public void KN0008_and_KN0010_apply_to_the_collapsed_template()
	{
		var tooLong = Run(Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", Template = "B", Collapsed = "{{new string('c', NotificationLimits.Template + 1)}}", Link = "b")] public static partial class B; }""");
		var badPlaceholder = Run(Usings + """[NotificationGroup("a", "A")] public static partial class A { [Notification("b", "B", Template = "B", Collapsed = "{others", Link = "b")] public static partial class B; }""");

		Assert.Equal(["KN0008"], tooLong.Ids);
		Assert.Contains("collapsed template", tooLong.GeneratorDiagnostics.Single().GetMessage());
		Assert.Equal(["KN0010"], badPlaceholder.Ids);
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
