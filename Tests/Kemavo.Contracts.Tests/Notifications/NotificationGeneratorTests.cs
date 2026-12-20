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
		[NotificationGroup("observation", "Observations", Description = "Market observations", Lifetime = "30d")]
		public static partial class ObservationNotifications
		{
			[NotificationGroup("important", "Important events")]
			public static partial class Important
			{
				[Notification("opened", "Observation opened", Icon = "eye", Locked = NotificationChannels.Push, Lifetime = "12h",
					Template = "Observation <b>{name}</b> was {state}", Collapsed = "{count} observations were {state}", Link = "observations/{slug}?by={name}")]
				public sealed partial class Opened;
			}
		}
		""";

	private static string Group(string notification) => Usings + $$"""[NotificationGroup("a", "A")] public static partial class A { {{notification}} }""";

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
		Assert.Contains("sealed partial class Opened : global::Kemavo.Contracts.Notifications.Notification", important);
		Assert.Contains("parent: global::Plugin.ObservationNotifications.Group", important);
		Assert.Contains("lifetime: \"12h\", inheritLifetime: false", important);
		Assert.Contains("lifetime: \"30d\", inheritLifetime: false", result.Source("Plugin.ObservationNotifications.g.cs"));
		Assert.DoesNotContain("lifetime", important.Substring(0, important.IndexOf("sealed partial class Opened", StringComparison.Ordinal)));   // the group "important" inherits
	}

	[Fact]
	public void An_explicit_null_lifetime_is_told_from_an_omitted_one()
	{
		var result = Run(Group("""
			[Notification("off", "Off", Lifetime = null, Template = "Off", Link = "off")] public sealed partial class Off;
			[Notification("inherited", "Inherited", Template = "Inherited", Link = "inherited")] public sealed partial class Inherited;
			"""));
		var source = result.Source("Plugin.A.g.cs");
		var inherited = source.Substring(source.IndexOf("class Inherited", StringComparison.Ordinal));

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
		Assert.Contains("lifetime: null, inheritLifetime: false", source);
		Assert.DoesNotContain("lifetime", inherited);
	}

	[Fact]
	public void The_constructor_takes_each_placeholder_once_in_order_of_first_appearance()
		=> Assert.Contains("public Opened(string name, string state, string slug)", Run(Usings + Valid).Source("Plugin.ObservationNotifications.Important.g.cs"));

	[Theory]
	[InlineData("new ObservationNotifications.Important.Opened(\"Gas\", \"opened\", \"gas-1\")")]
	[InlineData("new ObservationNotifications.Important.Opened(name: \"Gas\", state: \"opened\", slug: \"gas-1\")")]
	[InlineData("new ObservationNotifications.Important.Opened(slug: \"gas-1\", name: \"Gas\", state: \"opened\") { Extra = \"1 reaction\" }")]
	public void A_notification_with_all_values_compiles(string expression)
		=> Assert.Empty(Run(Usings + Valid + $$"""
			public static class Sender
			{
				public static Notification M() => {{expression}};
			}
			""").CompilationErrors);

	[Theory]
	[InlineData("(\"Gas\", \"opened\")", "CS7036")]                                       // a value missing
	[InlineData("(\"Gas\", \"opened\", \"gas-1\", \"x\")", "CS1729")]                     // a value too many
	[InlineData("(name: \"Gas\", status: \"opened\", slug: \"g\")", "CS1739")]           // a wrong name
	public void A_missing_extra_or_misnamed_value_does_not_compile(string arguments, string error)
	{
		var result = Run(Usings + Valid + $$"""
			public static class Sender
			{
				public static Notification M() => new ObservationNotifications.Important.Opened{{arguments}};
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

	// ------------------------------------------------------------ audiences

	private const string Audiences = """
		public sealed class Ending : NotificationAudience
		{
			public override System.Threading.Tasks.Task RunAsync(INotificationSender send, System.Threading.CancellationToken cancellationToken) => System.Threading.Tasks.Task.CompletedTask;
		}

		public static class Outer
		{
			internal sealed class Nested : NotificationAudience
			{
				public override System.Threading.Tasks.Task RunAsync(INotificationSender send, System.Threading.CancellationToken cancellationToken) => System.Threading.Tasks.Task.CompletedTask;
			}
		}

		public abstract class Base : NotificationAudience;

		public sealed class Derived : Base
		{
			public override System.Threading.Tasks.Task RunAsync(INotificationSender send, System.Threading.CancellationToken cancellationToken) => System.Threading.Tasks.Task.CompletedTask;
		}
		""";

	[Fact]
	public void AddNotifications_registers_every_concrete_audience_scoped()
	{
		var registration = Run(Usings + Valid + Audiences).Source("NotificationRegistration.g.cs");

		Assert.Contains("TryAddScoped<global::Plugin.Ending>(services)", registration);
		Assert.Contains("TryAddScoped<global::Plugin.Outer.Nested>(services)", registration);
		Assert.Contains("TryAddScoped<global::Plugin.Derived>(services)", registration);
		Assert.DoesNotContain("global::Plugin.Base>", registration);
		Assert.Contains("INotificationCatalog", registration);
	}

	[Fact]
	public void An_assembly_with_audiences_only_gets_a_registration_without_a_catalog()
	{
		var result = Run(Usings + Audiences);

		Assert.Empty(result.CompilationErrors);
		Assert.Equal(["NotificationRegistration.g.cs"], result.HintNames);
		Assert.DoesNotContain("INotificationCatalog), ", result.Source("NotificationRegistration.g.cs"));
	}

	[Theory]
	[InlineData("public sealed class Generic<T> : NotificationAudience { public override System.Threading.Tasks.Task RunAsync(INotificationSender s, System.Threading.CancellationToken c) => System.Threading.Tasks.Task.CompletedTask; }")]
	[InlineData("public static class Outer { private sealed class Hidden : NotificationAudience { public override System.Threading.Tasks.Task RunAsync(INotificationSender s, System.Threading.CancellationToken c) => System.Threading.Tasks.Task.CompletedTask; } }")]
	public void KN0004_an_audience_that_cannot_be_registered(string declaration)
		=> Assert.Equal(["KN0004"], Run(Usings + declaration).Ids);

	// ------------------------------------------------------------ diagnostics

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
		=> Assert.Equal(["KN0002"], Run(Group("""
			[NotificationGroup("b", "B")] public static partial class B { }
			[Notification("b", "B", Template = "B", Link = "b")] public sealed partial class Bee;
			""")).Ids);

	[Fact]
	public void KN0003_a_notification_outside_a_group()
		=> Assert.Contains("KN0003", Run(Usings + """
			public static partial class Plain
			{
				[Notification("orphan", "Orphan", Template = "Orphan", Link = "orphan")]
				public sealed partial class Orphan;
			}
			""").Ids);

	[Theory]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public partial class A { }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static class A { }")]
	[InlineData("public static class Outer { [NotificationGroup(\"a\", \"A\")] public static partial class A { } }")]
	[InlineData("public static partial class Outer { [NotificationGroup(\"a\", \"A\")] private static partial class A { } }")]
	public void KN0004_a_group_the_generator_cannot_complete(string declaration)
		=> Assert.Contains("KN0004", Run(Usings + declaration).Ids);

	[Theory]
	[InlineData("public partial class B;")]                                  // not sealed
	[InlineData("public static partial class B;")]                           // static
	[InlineData("public abstract partial class B;")]                         // abstract
	[InlineData("public sealed class B;")]                                   // not partial
	[InlineData("private sealed partial class B;")]                          // not reachable
	[InlineData("public sealed partial class B : System.Exception;")]        // a base class of its own
	[InlineData("public sealed partial record B;")]                          // a record
	[InlineData("public sealed partial class B { [NotificationGroup(\"c\", \"C\")] public static partial class C { } }")]   // a group inside a notification
	public void KN0004_a_notification_the_generator_cannot_complete(string declaration)
		=> Assert.Contains("KN0004", Run(Group($$"""[Notification("b", "B", Template = "B", Link = "b")] {{declaration}}""")).Ids);

	[Theory]
	[InlineData("[NotificationGroup(\"a\", \" \")] public static partial class A { }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Link = \"b\")] public sealed partial class B; }")]
	[InlineData("[NotificationGroup(\"a\", \"A\")] public static partial class A { [Notification(\"b\", \"B\", Template = \"B\")] public sealed partial class B; }")]
	public void KN0005_a_missing_title_template_or_link(string declaration)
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
	[InlineData("title", "[Notification(\"b\", \"{0}\", Template = \"B\", Link = \"b\")]", 101)]
	[InlineData("description", "[Notification(\"b\", \"B\", Description = \"{0}\", Template = \"B\", Link = \"b\")]", 301)]
	[InlineData("template", "[Notification(\"b\", \"B\", Template = \"{0}\", Link = \"b\")]", 501)]
	[InlineData("collapsed template", "[Notification(\"b\", \"B\", Template = \"B\", Collapsed = \"{0}\", Link = \"b\")]", 501)]
	[InlineData("link", "[Notification(\"b\", \"B\", Template = \"B\", Link = \"{0}\")]", 201)]
	public void KN0008_a_text_longer_than_its_limit(string what, string attribute, int length)
	{
		var result = Run(Group(string.Format(System.Globalization.CultureInfo.InvariantCulture, attribute, new string('x', length)) + " public sealed partial class B;"));

		Assert.Equal(["KN0008"], result.Ids);
		Assert.Contains("The " + what + " of", result.GeneratorDiagnostics.Single().GetMessage());
	}

	[Fact]
	public void Texts_at_their_limit_are_accepted()
	{
		var result = Run(Usings + $$"""
			[NotificationGroup("a", "{{new string('t', NotificationLimits.Title)}}", Description = "{{new string('d', NotificationLimits.Description)}}")]
			public static partial class A
			{
				[Notification("b", "B", Icon = "{{new string('i', NotificationLimits.Icon)}}", Template = "{{new string('t', NotificationLimits.Template)}}",
					Collapsed = "{{new string('c', NotificationLimits.Template)}}", Link = "{{new string('l', NotificationLimits.Link)}}")]
				public sealed partial class B;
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

	[Theory]
	[InlineData("Template = \"Observation {0}\", Link = \"o\"")]
	[InlineData("Template = \"Observation {name\", Link = \"o\"")]
	[InlineData("Template = \"Observation }\", Link = \"o\"")]
	[InlineData("Template = \"O\", Link = \"o/{sl-ug}\"")]
	[InlineData("Template = \"O\", Collapsed = \"{count\", Link = \"o\"")]
	public void KN0010_an_invalid_placeholder(string parts)
		=> Assert.Equal(["KN0010"], Run(Group($$"""[Notification("b", "B", {{parts}})] public sealed partial class B;""")).Ids);

	[Theory]
	[InlineData("https://example.com/o")]
	[InlineData("//example.com/o")]
	[InlineData("javascript:alert(1)")]
	[InlineData("o/{slug} x")]
	public void KN0011_a_link_that_is_not_relative(string link)
		=> Assert.Equal(["KN0011"], Run(Group($$"""[Notification("b", "B", Template = "B", Link = "{{link}}")] public sealed partial class B;""")).Ids);

	[Theory]
	[InlineData("Comment")]
	[InlineData("comment!")]
	[InlineData("a23456789012345678901234567890123")]
	public void KN0012_an_invalid_icon(string icon)
		=> Assert.Equal(["KN0012"], Run(Group($$"""[Notification("b", "B", Icon = "{{icon}}", Template = "B", Link = "b")] public sealed partial class B;""")).Ids);

	[Theory]
	[InlineData("{name} and {others} others liked {slug}", "slug")]
	[InlineData("{count} people liked {post}", "post")]
	public void KN0013_a_collapsed_template_with_a_placeholder_the_template_does_not_have(string collapsed, string placeholder)
	{
		var result = Run(Group($$"""[Notification("b", "B", Template = "{name} liked it", Collapsed = "{{collapsed}}", Link = "posts/{slug}")] public sealed partial class B;"""));

		Assert.Equal(["KN0013"], result.Ids);
		Assert.Contains("{" + placeholder + "}", result.GeneratorDiagnostics.Single().GetMessage());
	}

	[Theory]
	[InlineData("Template = \"{others} liked it\", Link = \"posts\"", "template", "others")]
	[InlineData("Template = \"{count} liked it\", Link = \"posts\"", "template", "count")]
	[InlineData("Template = \"liked\", Link = \"posts/{others}\"", "link", "others")]
	[InlineData("Template = \"liked\", Link = \"posts/{count}\"", "link", "count")]
	public void KN0014_count_or_others_in_a_template_or_link(string parts, string where, string placeholder)
	{
		var result = Run(Group($$"""[Notification("b", "B", {{parts}})] public sealed partial class B;"""));

		Assert.Equal(["KN0014"], result.Ids);
		var message = result.GeneratorDiagnostics.Single().GetMessage();
		Assert.Contains("The " + where + " of", message);
		Assert.Contains("{" + placeholder + "}", message);
	}

	[Theory]
	[InlineData("7")]
	[InlineData("0d")]
	[InlineData("366d")]
	[InlineData("8761h")]
	[InlineData("1w")]
	[InlineData("1.5d")]
	[InlineData("seven days")]
	public void KN0015_an_invalid_lifetime(string lifetime)
	{
		Assert.Equal(["KN0015"], Run(Group($$"""[Notification("b", "B", Lifetime = "{{lifetime}}", Template = "B", Link = "b")] public sealed partial class B;""")).Ids);
		Assert.Equal(["KN0015"], Run(Usings + $$"""[NotificationGroup("a", "A", Lifetime = "{{lifetime}}")] public static partial class A { }""").Ids);
	}

	[Theory]
	[InlineData("1m")]
	[InlineData("525600m")]
	[InlineData("8760h")]
	[InlineData("365d")]
	public void Lifetimes_at_the_limits_are_accepted(string lifetime)
	{
		var result = Run(Group($$"""[Notification("b", "B", Lifetime = "{{lifetime}}", Template = "B", Link = "b")] public sealed partial class B;"""));

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
	}

	[Fact]
	public void A_written_priority_is_emitted_and_an_omitted_one_inherits()
	{
		var result = Run(Usings + """
			[NotificationGroup("a", "A", Priority = NotificationPriority.Urgent)]
			public static partial class A
			{
				[Notification("low", "Low", Priority = NotificationPriority.Low, Template = "Low", Link = "low")] public sealed partial class Low;
				[Notification("inherited", "Inherited", Template = "Inherited", Link = "inherited")] public sealed partial class Inherited;
			}
			""");
		var source = result.Source("Plugin.A.g.cs");

		Assert.Empty(result.GeneratorDiagnostics);
		Assert.Empty(result.CompilationErrors);
		Assert.Contains("priority: global::Kemavo.Contracts.Notifications.NotificationPriority.Urgent", source);
		Assert.Contains("priority: global::Kemavo.Contracts.Notifications.NotificationPriority.Low", source);
		Assert.DoesNotContain("priority", source.Substring(source.IndexOf("class Inherited", StringComparison.Ordinal)));
	}

	[Fact]
	public void KN0016_an_unknown_priority()
	{
		Assert.Equal(["KN0016"], Run(Usings + """[NotificationGroup("a", "A", Priority = (NotificationPriority)5)] public static partial class A { }""").Ids);
		Assert.Equal(["KN0016"], Run(Group("""[Notification("b", "B", Priority = (NotificationPriority)(-1), Template = "B", Link = "b")] public sealed partial class B;""")).Ids);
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
