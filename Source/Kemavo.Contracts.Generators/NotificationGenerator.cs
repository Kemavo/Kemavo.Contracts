using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kemavo.Contracts.Generators
{
	/// <summary>
	/// Turns [NotificationGroup] classes and [Notification] classes into NotificationGroup and
	/// NotificationType definitions, a typed Create factory per notification, one catalog of the
	/// assembly (INotificationCatalog) and an AddNotifications() extension that registers it.
	/// No reflection at run time.
	/// </summary>
	[Generator(LanguageNames.CSharp)]
	public sealed class NotificationGenerator : IIncrementalGenerator
	{
		private const string GroupAttributeName = "Kemavo.Contracts.Notifications.NotificationGroupAttribute";
		private const string NotificationAttributeName = "Kemavo.Contracts.Notifications.NotificationAttribute";
		private const string NotificationBaseName = "Kemavo.Contracts.Notifications.Notification";
		private const string AudienceBaseName = "Kemavo.Contracts.Notifications.NotificationAudience";
		private const string Ns = "global::Kemavo.Contracts.Notifications.";
		private const int KnownChannels = 1 | 2 | 4;

		// The same numbers as Kemavo.Contracts.Notifications.NotificationLimits.
		private const int MaxName = 64;
		private const int MaxKey = 128;
		private const int MaxTitle = 100;
		private const int MaxDescription = 300;
		private const int MaxTemplate = 500;
		private const int MaxLink = 200;
		private const int MaxIcon = 32;
		private const string Count = "count";
		private const string Others = "others";

		/// <inheritdoc />
		public void Initialize(IncrementalGeneratorInitializationContext context)
		{
			var groups = context.SyntaxProvider.ForAttributeWithMetadataName(
				GroupAttributeName,
				static (node, _) => node is ClassDeclarationSyntax,
				static (ctx, ct) => ReadGroup(ctx, ct));

			var notifications = context.SyntaxProvider.ForAttributeWithMetadataName(
				NotificationAttributeName,
				static (node, _) => node is TypeDeclarationSyntax,
				static (ctx, ct) => ReadNotification(ctx, ct));

			var audiences = context.SyntaxProvider.CreateSyntaxProvider(
				static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
				static (ctx, ct) => ReadAudience(ctx, ct));

			var assembly = context.CompilationProvider.Select(static (compilation, _) => new AssemblyModel(
				compilation.AssemblyName ?? "Assembly",
				SafeName(compilation.AssemblyName ?? "Assembly"),
				compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IServiceCollection") is not null
					&& compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions") is not null));

			var all = groups.Where(static g => g is not null).Collect()
				.Combine(notifications.Where(static n => n is not null).Collect())
				.Combine(audiences.Where(static a => a is not null).Collect())
				.Combine(assembly);

			context.RegisterSourceOutput(all, static (spc, source) => Execute(spc, source.Left.Left.Left!, source.Left.Left.Right!, source.Left.Right!, source.Right));
		}

		// ---------------------------------------------------------------- reading

		private static GroupModel? ReadGroup(GeneratorAttributeSyntaxContext ctx, CancellationToken cancellationToken)
		{
			if (ctx.TargetSymbol is not INamedTypeSymbol type || ctx.Attributes.Length == 0)
				return null;

			var attribute = ctx.Attributes[0];
			if (attribute.ConstructorArguments.Length < 2)
				return null;

			var location = LocationOf(attribute, type, cancellationToken);
			var problems = ImmutableArray.CreateBuilder<Problem>();
			var display = type.ToDisplayString();

			if (!type.IsStatic)
				problems.Add(new Problem("KN0004", location, $"The notification group '{display}' must be a static partial class"));
			if (IsNotification(type))
				problems.Add(new Problem("KN0004", location, $"'{display}' cannot be both a notification group and a notification"));
			CheckEnclosing(type, location, display, problems, cancellationToken);

			string? parentId = null;
			for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
			{
				if (IsGroup(outer))
				{
					parentId = Id(outer);
					break;
				}
			}

			var named = Named(attribute);
			return new GroupModel(
				Id(type),
				display,
				parentId,
				NamespaceOf(type),
				new EquatableArray<EnclosingType>(Chain(type)),
				attribute.ConstructorArguments[0].Value as string ?? string.Empty,
				attribute.ConstructorArguments[1].Value as string ?? string.Empty,
				String(named, "Description"),
				NullableInt(named, "Channels"),
				NullableInt(named, "Configurable"),
				NullableInt(named, "Locked") ?? 0,
				String(named, "Lifetime"),
				named.ContainsKey("Lifetime"),
				NullableInt(named, "Priority"),
				NullableInt(named, "Order") ?? 0,
				location,
				problems.Count == 0,
				new EquatableArray<Problem>(problems.ToImmutable()));
		}

		private static NotificationModel? ReadNotification(GeneratorAttributeSyntaxContext ctx, CancellationToken cancellationToken)
		{
			if (ctx.TargetSymbol is not INamedTypeSymbol type || ctx.Attributes.Length == 0)
				return null;

			var attribute = ctx.Attributes[0];
			if (attribute.ConstructorArguments.Length < 2)
				return null;

			var location = LocationOf(attribute, type, cancellationToken);
			var problems = ImmutableArray.CreateBuilder<Problem>();
			var display = type.ToDisplayString();

			var shape = $"Declare the notification '{display}' as 'public sealed partial class {type.Name};'";
			if (type.IsStatic || type.IsAbstract || !type.IsSealed || type.TypeKind != TypeKind.Class || type.IsRecord)
				problems.Add(new Problem("KN0004", location, shape + ": a sealed class, not static, abstract or a record"));
			if (type.BaseType is { } baseType && baseType.SpecialType != SpecialType.System_Object && baseType.ToDisplayString() != NotificationBaseName)
				problems.Add(new Problem("KN0004", location, shape + ": the generator makes it derive from Notification, so it cannot have a base class of its own"));
			CheckEnclosing(type, location, display, problems, cancellationToken);

			var inGroup = type.ContainingType is { } containing && IsGroup(containing);
			var named = Named(attribute);
			return new NotificationModel(
				Id(type),
				display,
				type.Name,
				type.ContainingType is null ? string.Empty : Id(type.ContainingType),
				inGroup,
				attribute.ConstructorArguments[0].Value as string ?? string.Empty,
				attribute.ConstructorArguments[1].Value as string ?? string.Empty,
				String(named, "Template") ?? string.Empty,
				String(named, "Link") ?? string.Empty,
				String(named, "Collapsed"),
				String(named, "Icon"),
				String(named, "Description"),
				String(named, "Lifetime"),
				named.ContainsKey("Lifetime"),
				NullableInt(named, "Priority"),
				NullableInt(named, "Channels"),
				NullableInt(named, "Configurable"),
				NullableInt(named, "Locked") ?? 0,
				NullableInt(named, "Order") ?? 0,
				location,
				inGroup && problems.Count == 0,
				new EquatableArray<Problem>(problems.ToImmutable()));
		}

		private static AudienceModel? ReadAudience(GeneratorSyntaxContext ctx, CancellationToken cancellationToken)
		{
			if (ctx.SemanticModel.GetDeclaredSymbol((ClassDeclarationSyntax)ctx.Node, cancellationToken) is not INamedTypeSymbol type || type.IsAbstract)
				return null;

			var isAudience = false;
			for (var current = type.BaseType; current is not null; current = current.BaseType)
			{
				if (current.ToDisplayString() == AudienceBaseName)
				{
					isAudience = true;
					break;
				}
			}

			if (!isAudience)
				return null;

			var location = LocationInfo.From(type.Locations.FirstOrDefault());
			var problems = ImmutableArray.CreateBuilder<Problem>();
			var display = type.ToDisplayString();
			for (var current = type; current is not null; current = current.ContainingType)
			{
				if (current.IsGenericType)
					problems.Add(new Problem("KN0004", location, $"The notification audience '{display}' cannot be generic or inside a generic type: AddNotifications() registers it by its type"));
				if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
					problems.Add(new Problem("KN0004", location, $"The notification audience '{display}' must be public or internal, and so must the types around it, so AddNotifications() can register it"));
			}

			return new AudienceModel(Id(type), problems.Count == 0, new EquatableArray<Problem>(problems.ToImmutable()));
		}

		/// <summary>The type and every type around it: partial, not generic, public or internal, not inside a notification.</summary>
		private static void CheckEnclosing(INamedTypeSymbol type, LocationInfo location, string display, ImmutableArray<Problem>.Builder problems, CancellationToken cancellationToken)
		{
			for (var current = type; current is not null; current = current.ContainingType)
			{
				var name = current.ToDisplayString();
				var isPartial = current.DeclaringSyntaxReferences.Any(r =>
					r.GetSyntax(cancellationToken) is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

				if (!isPartial)
					problems.Add(new Problem("KN0004", location, $"'{name}' must be partial, so the generator can complete '{display}'"));
				if (current.IsGenericType)
					problems.Add(new Problem("KN0004", location, $"'{name}' cannot be generic, because it holds notifications"));
				if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
					problems.Add(new Problem("KN0004", location, $"'{name}' must be public or internal, so the assembly's notification catalog can list '{display}'"));
				if (!ReferenceEquals(current, type) && IsNotification(current))
					problems.Add(new Problem("KN0004", location, $"'{display}' cannot be declared inside the notification '{name}'"));
			}
		}

		private static bool IsGroup(INamedTypeSymbol type) => HasAttribute(type, GroupAttributeName);

		private static bool IsNotification(INamedTypeSymbol type) => HasAttribute(type, NotificationAttributeName);

		private static bool HasAttribute(INamedTypeSymbol type, string name)
			=> type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == name);

		private static LocationInfo LocationOf(AttributeData attribute, ISymbol symbol, CancellationToken cancellationToken)
			=> LocationInfo.From(attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? symbol.Locations.FirstOrDefault());

		private static string Id(INamedTypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

		private static string NamespaceOf(INamedTypeSymbol type)
			=> type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : string.Empty;

		private static ImmutableArray<EnclosingType> Chain(INamedTypeSymbol type)
		{
			var chain = new List<EnclosingType>();
			for (var current = type; current is not null; current = current.ContainingType)
			{
				var keyword = current.TypeKind switch
				{
					TypeKind.Struct => current.IsRecord ? "record struct" : "struct",
					TypeKind.Interface => "interface",
					_ => current.IsRecord ? "record" : "class",
				};
				chain.Add(new EnclosingType(current.Name, keyword, current.IsStatic));
			}

			chain.Reverse();
			return chain.ToImmutableArray();
		}

		private static Dictionary<string, TypedConstant> Named(AttributeData attribute)
		{
			var named = new Dictionary<string, TypedConstant>(StringComparer.Ordinal);
			foreach (var pair in attribute.NamedArguments)
				named[pair.Key] = pair.Value;
			return named;
		}

		private static string? String(Dictionary<string, TypedConstant> named, string name)
			=> named.TryGetValue(name, out var value) ? value.Value as string : null;

		private static int? NullableInt(Dictionary<string, TypedConstant> named, string name)
			=> named.TryGetValue(name, out var value) ? value.Value as int? : null;

		// ---------------------------------------------------------------- checking

		private static void Execute(SourceProductionContext context, ImmutableArray<GroupModel> groups, ImmutableArray<NotificationModel> notifications, ImmutableArray<AudienceModel> audiences, AssemblyModel assembly)
		{
			if (groups.IsDefaultOrEmpty && notifications.IsDefaultOrEmpty && audiences.IsDefaultOrEmpty)
				return;

			// A class declared in several partial files is read once per file: keep one.
			var uniqueAudiences = audiences.GroupBy(a => a.Id).Select(g => g.First()).OrderBy(a => a.Id, StringComparer.Ordinal).ToList();

			foreach (var problem in groups.SelectMany(g => g.Problems).Concat(notifications.SelectMany(n => n.Problems)).Concat(uniqueAudiences.SelectMany(a => a.Problems)))
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ById(problem.Id), problem.Location.ToLocation(), problem.Argument));

			var byId = new Dictionary<string, GroupModel>(StringComparer.Ordinal);
			foreach (var group in groups.OrderBy(g => g.Location, LocationComparer.Instance))
			{
				if (!byId.ContainsKey(group.Id))
					byId.Add(group.Id, group);
			}

			var keys = new Dictionary<string, string>(StringComparer.Ordinal);
			string KeyOf(GroupModel group)
			{
				if (keys.TryGetValue(group.Id, out var known))
					return known;

				var key = group.ParentId is not null && byId.TryGetValue(group.ParentId, out var parent)
					? KeyOf(parent) + "." + group.Name
					: group.Name;
				keys[group.Id] = key;
				return key;
			}

			var used = new HashSet<string>(StringComparer.Ordinal);
			foreach (var group in byId.Values.OrderBy(g => g.Location, LocationComparer.Instance))
			{
				var key = KeyOf(group);
				var at = group.Location.ToLocation();
				CheckName(context, at, group.Name, key);
				CheckText(context, at, "title", group.Title, MaxTitle, key, required: true);
				CheckText(context, at, "description", group.Description, MaxDescription, key, required: false);
				CheckChannels(context, at, key, group.Channels, group.Configurable, group.Locked);
				CheckLifetime(context, at, group.Lifetime, key);
				CheckPriority(context, at, group.Priority, key);
				if (!used.Add(key))
				{
					var isTopLevel = group.ParentId is null || !byId.ContainsKey(group.ParentId);
					context.ReportDiagnostic(Diagnostic.Create(isTopLevel ? Diagnostics.DuplicateTopLevelGroup : Diagnostics.DuplicateKey, at, key));
				}
			}

			var placeholders = new Dictionary<string, List<string>>(StringComparer.Ordinal);
			foreach (var notification in notifications.OrderBy(n => n.Location, LocationComparer.Instance))
			{
				var at = notification.Location.ToLocation();
				if (!notification.InGroup || !byId.TryGetValue(notification.ContainingId, out var group))
				{
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.OutsideGroup, at, notification.Display));
					continue;
				}

				var key = KeyOf(group) + "." + notification.Name;
				CheckName(context, at, notification.Name, key);
				CheckText(context, at, "title", notification.Title, MaxTitle, key, required: true);
				CheckText(context, at, "description", notification.Description, MaxDescription, key, required: false);
				CheckText(context, at, "template", notification.Template, MaxTemplate, key, required: true);
				CheckText(context, at, "link", notification.Link, MaxLink, key, required: true);
				CheckText(context, at, "collapsed template", notification.Collapsed, MaxTemplate, key, required: false);
				CheckChannels(context, at, key, notification.Channels, notification.Configurable, notification.Locked);
				CheckLifetime(context, at, notification.Lifetime, key);
				CheckPriority(context, at, notification.Priority, key);

				if (notification.Icon is not null && !IsValidName(notification.Icon, MaxIcon))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidIcon, at, notification.Icon, key));
				if (notification.Link.Length > 0 && !IsRelativeLink(notification.Link))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.LinkNotRelative, at, notification.Link, key));

				var names = new List<string>();
				if (!Placeholders(notification.Template, names))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidPlaceholder, at, "template", key));
				foreach (var reserved in names.Where(IsReserved))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ReservedOthers, at, "template", key, reserved));
				var inTemplate = names.ToList();

				var inLink = new List<string>();
				if (!Placeholders(notification.Link, inLink))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidPlaceholder, at, "link", key));
				foreach (var reserved in inLink.Where(IsReserved))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ReservedOthers, at, "link", key, reserved));
				foreach (var name in inLink.Where(n => !names.Contains(n)))
					names.Add(name);
				names.RemoveAll(IsReserved);
				placeholders[notification.Id] = names;

				if (!string.IsNullOrWhiteSpace(notification.Collapsed))
				{
					var inCollapsed = new List<string>();
					if (!Placeholders(notification.Collapsed!, inCollapsed))
						context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidPlaceholder, at, "collapsed template", key));
					foreach (var name in inCollapsed.Where(n => !IsReserved(n) && !inTemplate.Contains(n)))
						context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CollapsedPlaceholder, at, key, name));
				}

				if (!used.Add(key))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.DuplicateKey, at, key));
			}

			Emit(context, byId, notifications, placeholders, uniqueAudiences.Where(a => a.CanEmit).Select(a => a.Id).ToList(), assembly, KeyOf);
		}

		private static bool IsReserved(string placeholder) => placeholder is Count or Others;

		private static void CheckPriority(SourceProductionContext context, Location at, int? priority, string key)
		{
			if (priority is not null and not (0 or 1 or 2))
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownPriority, at, priority.Value, key));
		}

		private static string Priority(int priority) => priority switch
		{
			0 => Ns + "NotificationPriority.Normal",
			1 => Ns + "NotificationPriority.Low",
			2 => Ns + "NotificationPriority.Urgent",
			_ => "(" + Ns + "NotificationPriority)" + priority.ToString(CultureInfo.InvariantCulture),
		};

		/// <summary>The same rule as NotificationLifetime at run time: digits and m, h or d; 1 minute to 365 days.</summary>
		private static void CheckLifetime(SourceProductionContext context, Location at, string? lifetime, string key)
		{
			if (string.IsNullOrWhiteSpace(lifetime))
				return;

			var text = lifetime!;
			var valid = text.Length is >= 2 and <= 8
				&& text.Take(text.Length - 1).All(c => c is >= '0' and <= '9')
				&& int.TryParse(text.Substring(0, text.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var amount)
				&& text[text.Length - 1] switch
				{
					'm' => amount >= 1 && amount <= 365 * 24 * 60,
					'h' => amount >= 1 && amount <= 365 * 24,
					'd' => amount >= 1 && amount <= 365,
					_ => false,
				};

			if (!valid)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidLifetime, at, text, key));
		}

		private static void CheckName(SourceProductionContext context, Location at, string name, string key)
		{
			if (!IsValidName(name, MaxName))
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidName, at, name));
			if (key.Length > MaxKey)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.KeyTooLong, at, key));
		}

		private static void CheckText(SourceProductionContext context, Location at, string what, string? text, int max, string key, bool required)
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				if (required)
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MissingText, at, what, key));
			}
			else if (text!.Length > max)
			{
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.TooLong, at, what, key, text.Length, max));
			}
		}

		private static void CheckChannels(SourceProductionContext context, Location at, string key, int? channels, int? configurable, int locked)
		{
			if (((channels ?? 0) & ~KnownChannels) != 0)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownChannel, at, "Channels", key));
			if (((configurable ?? 0) & ~KnownChannels) != 0)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownChannel, at, "Configurable", key));
			if ((locked & ~KnownChannels) != 0)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownChannel, at, "Locked", key));
		}

		// The same rules as NotificationKey and NotificationTemplate at run time.

		private static bool IsValidName(string name, int max)
		{
			if (name.Length == 0 || name.Length > max || name[0] is not (>= 'a' and <= 'z') || !IsLowerLetterOrDigit(name[name.Length - 1]))
				return false;

			foreach (var c in name)
			{
				if (!IsLowerLetterOrDigit(c) && c is not ('-' or '_'))
					return false;
			}

			return true;
		}

		private static bool IsLowerLetterOrDigit(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9');

		private static bool IsAsciiLetter(char c) => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');

		private static bool IsIdentifier(string name)
		{
			if (name.Length == 0 || !(IsAsciiLetter(name[0]) || name[0] == '_'))
				return false;

			foreach (var c in name)
			{
				if (!IsAsciiLetter(c) && c is not (>= '0' and <= '9') && c != '_')
					return false;
			}

			return true;
		}

		private static bool Placeholders(string text, List<string> names)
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
						return false;

					var name = text.Substring(i + 1, end - i - 1);
					if (!IsIdentifier(name))
						return false;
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

					return false;
				}
			}

			return true;
		}

		private static bool IsRelativeLink(string link)
		{
			if (link.StartsWith("//", StringComparison.Ordinal) || link.StartsWith("\\", StringComparison.Ordinal))
				return false;

			foreach (var c in link)
			{
				if (char.IsWhiteSpace(c) || char.IsControl(c))
					return false;
			}

			var colon = link.IndexOf(':');
			if (colon <= 0)
				return true;

			var delimiter = link.IndexOfAny(new[] { '/', '?', '#', '{' });
			if (delimiter >= 0 && delimiter < colon)
				return true;

			if (!IsAsciiLetter(link[0]))
				return true;

			for (var i = 0; i < colon; i++)
			{
				var c = link[i];
				if (!IsAsciiLetter(c) && c is not (>= '0' and <= '9') && c is not ('+' or '-' or '.'))
					return true;
			}

			return false;
		}

		// ---------------------------------------------------------------- writing

		private static void Emit(
			SourceProductionContext context,
			Dictionary<string, GroupModel> byId,
			ImmutableArray<NotificationModel> notifications,
			Dictionary<string, List<string>> placeholders,
			List<string> audiences,
			AssemblyModel assembly,
			Func<GroupModel, string> keyOf)
		{
			var emitted = byId.Values.Where(g => g.CanEmit).ToList();
			if (emitted.Count == 0)
			{
				if (audiences.Count > 0 && assembly.HasDependencyInjection)
					context.AddSource("NotificationRegistration.g.cs", WriteRegistration(assembly, hasCatalog: false, audiences));
				return;
			}

			var notificationsByGroup = notifications
				.Where(n => n.CanEmit && byId.TryGetValue(n.ContainingId, out var g) && g.CanEmit)
				.GroupBy(n => n.ContainingId)
				.ToDictionary(
					g => g.Key,
					g => g.OrderBy(n => n.Order).ThenBy(n => n.Location, LocationComparer.Instance).ToList(),
					StringComparer.Ordinal);

			string? EmittedParent(GroupModel group)
				=> group.ParentId is not null && byId.TryGetValue(group.ParentId, out var parent) && parent.CanEmit ? parent.Id : null;

			foreach (var group in emitted)
			{
				notificationsByGroup.TryGetValue(group.Id, out var own);
				context.AddSource(HintName(group.Id) + ".g.cs", WriteGroup(group, EmittedParent(group), own ?? new List<NotificationModel>(), placeholders, assembly, keyOf));
			}

			// Catalog order: parents first; siblings by Order, then declaration order.
			var ordered = new List<GroupModel>();
			void Visit(string? parentId)
			{
				foreach (var child in emitted.Where(g => EmittedParent(g) == parentId).OrderBy(g => g.Order).ThenBy(g => g.Location, LocationComparer.Instance))
				{
					ordered.Add(child);
					Visit(child.Id);
				}
			}

			Visit(null);

			var types = ordered
				.SelectMany(g => notificationsByGroup.TryGetValue(g.Id, out var list) ? list.Select(n => n.Id + ".Definition") : Enumerable.Empty<string>())
				.ToList();
			context.AddSource("NotificationCatalog.g.cs", WriteCatalog(assembly, ordered.Select(g => g.Id + ".Group").ToList(), types));

			if (assembly.HasDependencyInjection)
				context.AddSource("NotificationRegistration.g.cs", WriteRegistration(assembly, hasCatalog: true, audiences));
		}

		private static string WriteGroup(
			GroupModel group,
			string? parentId,
			List<NotificationModel> notifications,
			Dictionary<string, List<string>> placeholders,
			AssemblyModel assembly,
			Func<GroupModel, string> keyOf)
		{
			var sb = new StringBuilder();
			sb.AppendLine("// <auto-generated/>");
			sb.AppendLine("#nullable enable");
			sb.AppendLine();

			var indent = string.Empty;
			if (group.Namespace.Length > 0)
			{
				sb.Append("namespace ").AppendLine(group.Namespace);
				sb.AppendLine("{");
				indent = "\t";
			}

			foreach (var enclosing in group.Chain)
			{
				sb.Append(indent).Append(enclosing.IsStatic ? "static partial " : "partial ").Append(enclosing.Keyword).Append(' ').AppendLine(enclosing.Name);
				sb.Append(indent).AppendLine("{");
				indent += "\t";
			}

			var key = keyOf(group);
			sb.Append(indent).Append("/// <summary>The key of this group, <c>").Append(Xml(key)).AppendLine("</c>.</summary>");
			sb.Append(indent).Append("public const string Key = ").Append(Literal(key)).AppendLine(";");
			sb.AppendLine();
			sb.Append(indent).Append("private static readonly ").Append(Ns).Append("NotificationGroup __KemavoNotificationGroup = new ").Append(Ns).AppendLine("NotificationGroup(");
			sb.Append(indent).Append("\tparent: ").Append(parentId is null ? "null" : parentId + ".Group").AppendLine(",");
			sb.Append(indent).Append("\tname: ").Append(Literal(group.Name)).AppendLine(",");
			sb.Append(indent).Append("\ttitle: ").Append(Literal(group.Title)).AppendLine(",");
			sb.Append(indent).Append("\tdescription: ").Append(LiteralOrNull(group.Description)).AppendLine(",");
			sb.Append(indent).Append("\tchannels: ").Append(Channels(group.Channels)).AppendLine(",");
			sb.Append(indent).Append("\tconfigurable: ").Append(Channels(group.Configurable)).AppendLine(",");
			sb.Append(indent).Append("\tlocked: ").Append(Channels(group.Locked)).AppendLine(",");
			if (group.LifetimeSet)
				sb.Append(indent).Append("\tlifetime: ").Append(LiteralOrNull(string.IsNullOrWhiteSpace(group.Lifetime) ? null : group.Lifetime)).AppendLine(", inheritLifetime: false,");
			if (group.Priority is { } groupPriority)
				sb.Append(indent).Append("\tpriority: ").Append(Priority(groupPriority)).AppendLine(",");
			sb.Append(indent).Append("\torder: ").Append(group.Order.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
			sb.Append(indent).Append("\tdeclaration: ").Append(Literal(group.Display + " (" + assembly.Name + ")")).AppendLine(");");
			sb.AppendLine();
			sb.Append(indent).Append("/// <summary>The notification group <c>").Append(Xml(key)).AppendLine("</c>.</summary>");
			sb.Append(indent).Append("public static ").Append(Ns).AppendLine("NotificationGroup Group => __KemavoNotificationGroup;");

			foreach (var notification in notifications)
			{
				sb.AppendLine();
				WriteNotification(sb, indent, group, notification, key + "." + notification.Name, placeholders[notification.Id], assembly);
			}

			for (var i = group.Chain.Items.Length; i > 0; i--)
			{
				indent = indent.Substring(1);
				sb.Append(indent).AppendLine("}");
			}

			if (group.Namespace.Length > 0)
				sb.AppendLine("}");

			return sb.ToString();
		}

		private static void WriteNotification(StringBuilder sb, string indent, GroupModel group, NotificationModel notification, string key, List<string> names, AssemblyModel assembly)
		{
			sb.Append(indent).Append("sealed partial class ").Append(notification.ClassName).Append(" : ").Append(Ns).AppendLine("Notification");
			sb.Append(indent).AppendLine("{");
			var inner = indent + "\t";

			sb.Append(inner).Append("/// <summary>The key of this notification, <c>").Append(Xml(key)).AppendLine("</c>.</summary>");
			sb.Append(inner).Append("public const string Key = ").Append(Literal(key)).AppendLine(";");
			sb.AppendLine();
			sb.Append(inner).Append("private static readonly ").Append(Ns).Append("NotificationType __KemavoNotificationType = new ").Append(Ns).AppendLine("NotificationType(");
			sb.Append(inner).Append("\tgroup: ").Append(group.Id).AppendLine(".Group,");
			sb.Append(inner).Append("\tname: ").Append(Literal(notification.Name)).AppendLine(",");
			sb.Append(inner).Append("\ttitle: ").Append(Literal(notification.Title)).AppendLine(",");
			sb.Append(inner).Append("\ttemplate: ").Append(Literal(notification.Template)).AppendLine(",");
			sb.Append(inner).Append("\tlink: ").Append(Literal(notification.Link)).AppendLine(",");
			sb.Append(inner).Append("\tcollapsed: ").Append(LiteralOrNull(string.IsNullOrWhiteSpace(notification.Collapsed) ? null : notification.Collapsed)).AppendLine(",");
			sb.Append(inner).Append("\ticon: ").Append(LiteralOrNull(notification.Icon)).AppendLine(",");
			sb.Append(inner).Append("\tdescription: ").Append(LiteralOrNull(notification.Description)).AppendLine(",");
			if (notification.LifetimeSet)
				sb.Append(inner).Append("\tlifetime: ").Append(LiteralOrNull(string.IsNullOrWhiteSpace(notification.Lifetime) ? null : notification.Lifetime)).AppendLine(", inheritLifetime: false,");
			if (notification.Priority is { } priority)
				sb.Append(inner).Append("\tpriority: ").Append(Priority(priority)).AppendLine(",");
			sb.Append(inner).Append("\tchannels: ").Append(Channels(notification.Channels)).AppendLine(",");
			sb.Append(inner).Append("\tconfigurable: ").Append(Channels(notification.Configurable)).AppendLine(",");
			sb.Append(inner).Append("\tlocked: ").Append(Channels(notification.Locked)).AppendLine(",");
			sb.Append(inner).Append("\torder: ").Append(notification.Order.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
			sb.Append(inner).Append("\tdeclaration: ").Append(Literal(notification.Display + " (" + assembly.Name + ")")).AppendLine(");");
			sb.AppendLine();
			sb.Append(inner).Append("/// <summary>The definition of <c>").Append(Xml(key)).AppendLine("</c>.</summary>");
			sb.Append(inner).Append("public static ").Append(Ns).AppendLine("NotificationType Definition => __KemavoNotificationType;");
			sb.AppendLine();
			sb.Append(inner).Append("/// <summary>A notification <c>").Append(Xml(key)).Append("</c>: ").Append(Xml(notification.Template)).AppendLine("</summary>");
			foreach (var name in names)
				sb.Append(inner).Append("/// <param name=\"").Append(name).Append("\">The value of <c>{").Append(name).AppendLine("}</c>: plain text, never HTML, at most 256 characters.</param>");
			sb.Append(inner).Append("public ").Append(notification.ClassName).Append('(');
			sb.Append(string.Join(", ", names.Select(n => "string " + Parameter(n))));
			sb.AppendLine(")");
			sb.Append(inner).Append("\t: base(__KemavoNotificationType, new global::System.Collections.Generic.Dictionary<string, string>(")
				.Append(names.Count.ToString(CultureInfo.InvariantCulture)).Append(", global::System.StringComparer.Ordinal)");
			if (names.Count == 0)
			{
				sb.AppendLine(")");
			}
			else
			{
				sb.AppendLine();
				sb.Append(inner).AppendLine("\t{");
				foreach (var name in names)
					sb.Append(inner).Append("\t\t[").Append(Literal(name)).Append("] = ").Append(Parameter(name)).AppendLine(",");
				sb.Append(inner).AppendLine("\t})");
			}

			sb.Append(inner).AppendLine("{");
			sb.Append(inner).AppendLine("}");
			sb.Append(indent).AppendLine("}");
		}

		private static string WriteCatalog(AssemblyModel assembly, List<string> groups, List<string> types)
		{
			var name = "NotificationCatalog_" + assembly.SafeName;
			var sb = new StringBuilder();
			sb.AppendLine("// <auto-generated/>");
			sb.AppendLine("#nullable enable");
			sb.AppendLine();
			sb.AppendLine("namespace Kemavo.Contracts.Notifications.Generated");
			sb.AppendLine("{");
			sb.AppendLine("\t/// <summary>Every notification group and notification declared in this assembly, written by the Kemavo notifications generator.</summary>");
			sb.AppendLine("\t[global::System.CodeDom.Compiler.GeneratedCode(\"Kemavo.Contracts.Generators\", \"11.0\")]");
			sb.Append("\tinternal sealed class ").Append(name).Append(" : ").Append(Ns).AppendLine("INotificationCatalog");
			sb.AppendLine("\t{");
			sb.AppendLine("\t\t/// <summary>The one instance.</summary>");
			sb.Append("\t\tpublic static ").Append(name).Append(" Instance { get; } = new ").Append(name).AppendLine("();");
			sb.AppendLine();
			sb.Append("\t\tprivate ").Append(name).AppendLine("()");
			sb.AppendLine("\t\t{");
			sb.AppendLine("\t\t}");
			sb.AppendLine();
			sb.AppendLine("\t\t/// <inheritdoc />");
			sb.Append("\t\tpublic global::System.Collections.Generic.IReadOnlyList<").Append(Ns).Append("NotificationGroup> Groups { get; } = new ").Append(Ns).AppendLine("NotificationGroup[]");
			sb.AppendLine("\t\t{");
			foreach (var group in groups)
				sb.Append("\t\t\t").Append(group).AppendLine(",");
			sb.AppendLine("\t\t};");
			sb.AppendLine();
			sb.AppendLine("\t\t/// <inheritdoc />");
			sb.Append("\t\tpublic global::System.Collections.Generic.IReadOnlyList<").Append(Ns).Append("NotificationType> Types { get; } = new ").Append(Ns).AppendLine("NotificationType[]");
			sb.AppendLine("\t\t{");
			foreach (var type in types)
				sb.Append("\t\t\t").Append(type).AppendLine(",");
			sb.AppendLine("\t\t};");
			sb.AppendLine("\t}");
			sb.AppendLine("}");
			return sb.ToString();
		}

		private static string WriteRegistration(AssemblyModel assembly, bool hasCatalog, List<string> audiences)
		{
			const string Di = "global::Microsoft.Extensions.DependencyInjection.";
			var sb = new StringBuilder();
			sb.AppendLine("// <auto-generated/>");
			sb.AppendLine("#nullable enable");
			sb.AppendLine();
			sb.AppendLine("namespace Microsoft.Extensions.DependencyInjection");
			sb.AppendLine("{");
			sb.AppendLine("\t/// <summary>Registers the notifications declared in this assembly, written by the Kemavo notifications generator.</summary>");
			sb.AppendLine("\t[global::System.CodeDom.Compiler.GeneratedCode(\"Kemavo.Contracts.Generators\", \"11.0\")]");
			sb.Append("\tinternal static class KemavoNotificationsServiceCollectionExtensions_").AppendLine(assembly.SafeName);
			sb.AppendLine("\t{");
			sb.AppendLine("\t\t/// <summary>");
			sb.AppendLine("\t\t/// Registers this assembly's notification catalog as one <see cref=\"global::Kemavo.Contracts.Notifications.INotificationCatalog\"/>");
			sb.AppendLine("\t\t/// among many, and its notification audiences (scoped). Safe to call more than once.");
			sb.AppendLine("\t\t/// </summary>");
			sb.Append("\t\tpublic static ").Append(Di).Append("IServiceCollection AddNotifications(this ").Append(Di).AppendLine("IServiceCollection services)");
			sb.AppendLine("\t\t{");
			if (hasCatalog)
				sb.Append("\t\t\t").Append(Di).Append("Extensions.ServiceCollectionDescriptorExtensions.TryAddEnumerable(services, new ").Append(Di).Append("ServiceDescriptor(typeof(").Append(Ns).Append("INotificationCatalog), global::Kemavo.Contracts.Notifications.Generated.NotificationCatalog_").Append(assembly.SafeName).AppendLine(".Instance));");
			foreach (var audience in audiences)
				sb.Append("\t\t\t").Append(Di).Append("Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<").Append(audience).AppendLine(">(services);");
			sb.AppendLine("\t\t\treturn services;");
			sb.AppendLine("\t\t}");
			sb.AppendLine("\t}");
			sb.AppendLine("}");
			return sb.ToString();
		}

		private static string Parameter(string name)
			=> SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

		private static string Channels(int? value)
		{
			if (value is null)
				return "null";

			var names = new List<string>();
			if ((value.Value & 1) != 0) names.Add(Ns + "NotificationChannels.Inbox");
			if ((value.Value & 2) != 0) names.Add(Ns + "NotificationChannels.Push");
			if ((value.Value & 4) != 0) names.Add(Ns + "NotificationChannels.Credential");
			var unknown = value.Value & ~KnownChannels;
			if (unknown != 0) names.Add("(" + Ns + "NotificationChannels)" + unknown.ToString(CultureInfo.InvariantCulture));
			return names.Count == 0 ? Ns + "NotificationChannels.None" : string.Join(" | ", names);
		}

		private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

		private static string LiteralOrNull(string? value) => value is null ? "null" : Literal(value);

		private static string Xml(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

		private static string HintName(string id)
		{
			var sb = new StringBuilder();
			foreach (var c in id.Replace("global::", string.Empty))
				sb.Append(char.IsLetterOrDigit(c) || c == '.' ? c : '_');
			return sb.ToString();
		}

		private static string SafeName(string name)
		{
			var sb = new StringBuilder();
			foreach (var c in name)
				sb.Append(char.IsLetterOrDigit(c) ? c : '_');
			return sb.ToString();
		}

		private sealed class LocationComparer : IComparer<LocationInfo>
		{
			public static readonly LocationComparer Instance = new();

			public int Compare(LocationInfo? x, LocationInfo? y)
				=> x is null ? (y is null ? 0 : -1) : y is null ? 1 : x.CompareTo(y);
		}
	}
}
