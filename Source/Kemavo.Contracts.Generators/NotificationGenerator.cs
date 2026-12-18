using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kemavo.Contracts.Generators
{
	/// <summary>
	/// Turns [NotificationGroup] classes and [Notification] properties into NotificationGroup and
	/// NotificationType definitions, one catalog of the assembly (INotificationCatalog) and an
	/// AddNotifications() extension that registers it. No reflection at run time.
	/// </summary>
	[Generator(LanguageNames.CSharp)]
	public sealed class NotificationGenerator : IIncrementalGenerator
	{
		private const string GroupAttributeName = "Kemavo.Contracts.Notifications.NotificationGroupAttribute";
		private const string NotificationAttributeName = "Kemavo.Contracts.Notifications.NotificationAttribute";
		private const string NotificationTypeName = "Kemavo.Contracts.Notifications.NotificationType";
		private const string Ns = "global::Kemavo.Contracts.Notifications.";
		private const int KnownChannels = 1 | 2 | 4;
		private const int MaxNameLength = 64;
		private const int MaxKeyLength = 128;

		/// <inheritdoc />
		public void Initialize(IncrementalGeneratorInitializationContext context)
		{
			var groups = context.SyntaxProvider.ForAttributeWithMetadataName(
				GroupAttributeName,
				static (node, _) => node is ClassDeclarationSyntax,
				static (ctx, ct) => ReadGroup(ctx, ct));

			var notifications = context.SyntaxProvider.ForAttributeWithMetadataName(
				NotificationAttributeName,
				static (node, _) => node is PropertyDeclarationSyntax,
				static (ctx, ct) => ReadNotification(ctx, ct));

			var assembly = context.CompilationProvider.Select(static (compilation, _) => new AssemblyModel(
				SafeName(compilation.AssemblyName ?? "Assembly"),
				compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IServiceCollection") is not null
					&& compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions") is not null));

			var all = groups.Where(static g => g is not null).Collect()
				.Combine(notifications.Where(static n => n is not null).Collect())
				.Combine(assembly);

			context.RegisterSourceOutput(all, static (spc, source) => Execute(spc, source.Left.Left!, source.Left.Right!, source.Right));
		}

		// ---------------------------------------------------------------- reading

		private static GroupModel? ReadGroup(GeneratorAttributeSyntaxContext ctx, CancellationToken cancellationToken)
		{
			if (ctx.TargetSymbol is not INamedTypeSymbol type || ctx.Attributes.Length == 0)
				return null;

			var attribute = ctx.Attributes[0];
			if (attribute.ConstructorArguments.Length < 2)
				return null;

			var location = LocationInfo.From(attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? type.Locations.FirstOrDefault());
			var problems = ImmutableArray.CreateBuilder<Problem>();
			var display = type.ToDisplayString();

			if (!type.IsStatic)
				problems.Add(new Problem("KN0004", location, $"The notification group '{display}' must be a static partial class"));
			if (type.IsGenericType)
				problems.Add(new Problem("KN0004", location, $"The notification group '{display}' cannot be generic"));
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
				parentId,
				type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : string.Empty,
				new EquatableArray<EnclosingType>(Chain(type)),
				attribute.ConstructorArguments[0].Value as string ?? string.Empty,
				attribute.ConstructorArguments[1].Value as string ?? string.Empty,
				named.TryGetValue("Description", out var description) ? description.Value as string : null,
				named.TryGetValue("Channels", out var channels) ? channels.Value as int? : null,
				named.TryGetValue("Configurable", out var configurable) ? configurable.Value as int? : null,
				named.TryGetValue("Locked", out var locked) ? locked.Value as int? ?? 0 : 0,
				named.TryGetValue("Order", out var order) ? order.Value as int? ?? 0 : 0,
				location,
				problems.Count == 0,
				new EquatableArray<Problem>(problems.ToImmutable()));
		}

		private static NotificationModel? ReadNotification(GeneratorAttributeSyntaxContext ctx, CancellationToken cancellationToken)
		{
			if (ctx.TargetSymbol is not IPropertySymbol property || ctx.Attributes.Length == 0)
				return null;

			var attribute = ctx.Attributes[0];
			if (attribute.ConstructorArguments.Length < 3)
				return null;

			var location = LocationInfo.From(attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? property.Locations.FirstOrDefault());
			var problems = ImmutableArray.CreateBuilder<Problem>();
			var display = property.ContainingType.ToDisplayString() + "." + property.Name;
			var shape = $"Declare the notification '{display}' as 'public static partial NotificationType {property.Name} {{ get; }}'";

			if (!property.IsStatic)
				problems.Add(new Problem("KN0004", location, shape + ": it must be static"));
			if (!property.IsPartialDefinition)
				problems.Add(new Problem("KN0004", location, shape + ": it must be partial, without a body"));
			else if (property.PartialImplementationPart is not null)
				problems.Add(new Problem("KN0004", location, shape + ": the generator implements it, so do not"));
			if (property.SetMethod is not null || property.GetMethod is null)
				problems.Add(new Problem("KN0004", location, shape + ": it has only a getter"));
			if (property.Type.ToDisplayString() != NotificationTypeName)
				problems.Add(new Problem("KN0004", location, shape + ": its type is NotificationType"));
			if (!IsReachable(property.DeclaredAccessibility))
				problems.Add(new Problem("KN0004", location, shape + ": it must be public or internal"));

			var inGroup = IsGroup(property.ContainingType);
			if (inGroup)
				CheckEnclosing(property.ContainingType, location, property.ContainingType.ToDisplayString(), problems, cancellationToken);

			var named = Named(attribute);
			return new NotificationModel(
				Id(property.ContainingType),
				inGroup,
				property.Name,
				Accessibility(property.DeclaredAccessibility),
				attribute.ConstructorArguments[0].Value as string ?? string.Empty,
				attribute.ConstructorArguments[1].Value as string ?? string.Empty,
				attribute.ConstructorArguments[2].Value as string ?? string.Empty,
				named.TryGetValue("Description", out var description) ? description.Value as string : null,
				named.TryGetValue("Channels", out var channels) ? channels.Value as int? : null,
				named.TryGetValue("Configurable", out var configurable) ? configurable.Value as int? : null,
				named.TryGetValue("Locked", out var locked) ? locked.Value as int? ?? 0 : 0,
				location,
				inGroup && problems.Count == 0,
				new EquatableArray<Problem>(problems.ToImmutable()));
		}

		/// <summary>The type and every type around it must be partial, not generic, and reachable from the assembly.</summary>
		private static void CheckEnclosing(INamedTypeSymbol type, LocationInfo location, string display, ImmutableArray<Problem>.Builder problems, CancellationToken cancellationToken)
		{
			for (var current = type; current is not null; current = current.ContainingType)
			{
				var isPartial = current.DeclaringSyntaxReferences.Any(r =>
					r.GetSyntax(cancellationToken) is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

				if (!isPartial)
					problems.Add(new Problem("KN0004", location, $"'{current.ToDisplayString()}' must be partial, so the generator can add the definitions of '{display}'"));
				if (!ReferenceEquals(current, type) && current.IsGenericType)
					problems.Add(new Problem("KN0004", location, $"'{current.ToDisplayString()}' cannot be generic, because it encloses notifications"));
				if (!IsReachable(current.DeclaredAccessibility))
					problems.Add(new Problem("KN0004", location, $"'{current.ToDisplayString()}' must be public or internal, so the assembly's notification catalog can list '{display}'"));
			}
		}

		private static bool IsGroup(INamedTypeSymbol type)
			=> type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == GroupAttributeName);

		private static bool IsReachable(Accessibility accessibility)
			=> accessibility is Microsoft.CodeAnalysis.Accessibility.Public or Microsoft.CodeAnalysis.Accessibility.Internal or Microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal;

		private static string Id(INamedTypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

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
				chain.Add(new EnclosingType(current.Name, keyword, IsGroup(current)));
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

		private static string Accessibility(Accessibility accessibility) => accessibility switch
		{
			Microsoft.CodeAnalysis.Accessibility.Public => "public",
			Microsoft.CodeAnalysis.Accessibility.ProtectedOrInternal => "protected internal",
			_ => "internal",
		};

		// ---------------------------------------------------------------- checking

		private static void Execute(SourceProductionContext context, ImmutableArray<GroupModel> groups, ImmutableArray<NotificationModel> notifications, AssemblyModel assembly)
		{
			if (groups.IsDefaultOrEmpty && notifications.IsDefaultOrEmpty)
				return;

			foreach (var problem in groups.SelectMany(g => g.Problems).Concat(notifications.SelectMany(n => n.Problems)))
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
				CheckValues(context, group.Location, key, group.Name, group.Title, null, group.Channels, group.Configurable, group.Locked);
				if (!used.Add(key))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.DuplicateKey, group.Location.ToLocation(), key));
			}

			foreach (var notification in notifications.OrderBy(n => n.Location, LocationComparer.Instance))
			{
				if (!notification.InGroup || !byId.TryGetValue(notification.ContainingId, out var group))
				{
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.OutsideGroup, notification.Location.ToLocation(), notification.PropertyName));
					continue;
				}

				var key = KeyOf(group) + "." + notification.Name;
				CheckValues(context, notification.Location, key, notification.Name, notification.Title, notification.Template, notification.Channels, notification.Configurable, notification.Locked);
				if (!used.Add(key))
					context.ReportDiagnostic(Diagnostic.Create(Diagnostics.DuplicateKey, notification.Location.ToLocation(), key));
			}

			Emit(context, byId, notifications, assembly, KeyOf);
		}

		private static void CheckValues(SourceProductionContext context, LocationInfo location, string key, string name, string title, string? template, int? channels, int? configurable, int locked)
		{
			var at = location.ToLocation();

			if (!IsValidName(name))
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.InvalidName, at, name));
			if (key.Length > MaxKeyLength)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.KeyTooLong, at, key));
			if (string.IsNullOrWhiteSpace(title))
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MissingText, at, "title", key));
			if (template is not null && string.IsNullOrWhiteSpace(template))
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MissingText, at, "template", key));
			if (((channels ?? 0) & ~KnownChannels) != 0)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownChannel, at, "Channels", key));
			if (((configurable ?? 0) & ~KnownChannels) != 0)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownChannel, at, "Configurable", key));
			if ((locked & ~KnownChannels) != 0)
				context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnknownChannel, at, "Locked", key));
		}

		/// <summary>The same rule as NotificationKey.ValidateName at run time.</summary>
		private static bool IsValidName(string name)
		{
			if (name.Length == 0 || name.Length > MaxNameLength || name[0] is not (>= 'a' and <= 'z') || !IsLetterOrDigit(name[name.Length - 1]))
				return false;

			foreach (var c in name)
			{
				if (!IsLetterOrDigit(c) && c is not ('-' or '_'))
					return false;
			}

			return true;
		}

		private static bool IsLetterOrDigit(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9');

		// ---------------------------------------------------------------- writing

		private static void Emit(SourceProductionContext context, Dictionary<string, GroupModel> byId, ImmutableArray<NotificationModel> notifications, AssemblyModel assembly, Func<GroupModel, string> keyOf)
		{
			var emitted = byId.Values.Where(g => g.CanEmit).ToList();
			if (emitted.Count == 0)
				return;

			var notificationsByGroup = notifications
				.Where(n => n.CanEmit && byId.TryGetValue(n.ContainingId, out var g) && g.CanEmit)
				.GroupBy(n => n.ContainingId)
				.ToDictionary(g => g.Key, g => g.OrderBy(n => n.Location, LocationComparer.Instance).ToList(), StringComparer.Ordinal);

			foreach (var group in emitted)
			{
				notificationsByGroup.TryGetValue(group.Id, out var own);
				var parentGroup = group.ParentId is not null && byId.TryGetValue(group.ParentId, out var parent) && parent.CanEmit ? parent : null;
				context.AddSource(HintName(group.Id) + ".g.cs", WriteGroup(group, parentGroup, own ?? new List<NotificationModel>(), keyOf));
			}

			// Catalog order: parents first; siblings by Order, then declaration order.
			var ordered = new List<GroupModel>();
			void Visit(string? parentId)
			{
				var children = emitted
					.Where(g => (g.ParentId is not null && byId.ContainsKey(g.ParentId) && byId[g.ParentId].CanEmit ? g.ParentId : null) == parentId)
					.OrderBy(g => g.Order)
					.ThenBy(g => g.Location, LocationComparer.Instance);
				foreach (var child in children)
				{
					ordered.Add(child);
					Visit(child.Id);
				}
			}

			Visit(null);

			var types = ordered.SelectMany(g => notificationsByGroup.TryGetValue(g.Id, out var list) ? list.Select(n => g.Id + "." + n.PropertyName) : Enumerable.Empty<string>()).ToList();
			context.AddSource("NotificationCatalog.g.cs", WriteCatalog(assembly, ordered.Select(g => g.Id + ".Group").ToList(), types));

			if (assembly.HasDependencyInjection)
				context.AddSource("NotificationRegistration.g.cs", WriteRegistration(assembly));
		}

		private static string WriteGroup(GroupModel group, GroupModel? parent, List<NotificationModel> notifications, Func<GroupModel, string> keyOf)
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
				sb.Append(indent).Append(enclosing.IsGroup ? "static partial " : "partial ").Append(enclosing.Keyword).Append(' ').AppendLine(enclosing.Name);
				sb.Append(indent).AppendLine("{");
				indent += "\t";
			}

			var key = keyOf(group);
			sb.Append(indent).Append("private static readonly ").Append(Ns).Append("NotificationGroup __KemavoNotificationGroup = new ").Append(Ns).AppendLine("NotificationGroup(");
			sb.Append(indent).Append("\tparent: ").Append(parent is null ? "null" : parent.Id + ".Group").AppendLine(",");
			sb.Append(indent).Append("\tname: ").Append(Literal(group.Name)).AppendLine(",");
			sb.Append(indent).Append("\ttitle: ").Append(Literal(group.Title)).AppendLine(",");
			sb.Append(indent).Append("\tdescription: ").Append(LiteralOrNull(group.Description)).AppendLine(",");
			sb.Append(indent).Append("\tchannels: ").Append(Channels(group.Channels)).AppendLine(",");
			sb.Append(indent).Append("\tconfigurable: ").Append(Channels(group.Configurable)).AppendLine(",");
			sb.Append(indent).Append("\tlocked: ").Append(Channels(group.Locked)).AppendLine(",");
			sb.Append(indent).Append("\torder: ").Append(group.Order.ToString(System.Globalization.CultureInfo.InvariantCulture)).AppendLine(");");
			sb.AppendLine();
			sb.Append(indent).Append("/// <summary>The notification group <c>").Append(Escape(key)).AppendLine("</c>.</summary>");
			sb.Append(indent).Append("public static ").Append(Ns).AppendLine("NotificationGroup Group => __KemavoNotificationGroup;");

			foreach (var notification in notifications)
			{
				var field = "__KemavoNotification_" + notification.PropertyName;
				sb.AppendLine();
				sb.Append(indent).Append("private static readonly ").Append(Ns).Append("NotificationType ").Append(field).Append(" = new ").Append(Ns).AppendLine("NotificationType(");
				sb.Append(indent).AppendLine("\tgroup: __KemavoNotificationGroup,");
				sb.Append(indent).Append("\tname: ").Append(Literal(notification.Name)).AppendLine(",");
				sb.Append(indent).Append("\ttitle: ").Append(Literal(notification.Title)).AppendLine(",");
				sb.Append(indent).Append("\ttemplate: ").Append(Literal(notification.Template)).AppendLine(",");
				sb.Append(indent).Append("\tdescription: ").Append(LiteralOrNull(notification.Description)).AppendLine(",");
				sb.Append(indent).Append("\tchannels: ").Append(Channels(notification.Channels)).AppendLine(",");
				sb.Append(indent).Append("\tconfigurable: ").Append(Channels(notification.Configurable)).AppendLine(",");
				sb.Append(indent).Append("\tlocked: ").Append(Channels(notification.Locked)).AppendLine(");");
				sb.AppendLine();
				sb.Append(indent).Append(notification.Accessibility).Append(" static partial ").Append(Ns).Append("NotificationType ").Append(notification.PropertyName).Append(" => ").Append(field).AppendLine(";");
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

		private static string WriteRegistration(AssemblyModel assembly)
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
			sb.AppendLine("\t\t/// among many. Safe to call more than once.");
			sb.AppendLine("\t\t/// </summary>");
			sb.Append("\t\tpublic static ").Append(Di).Append("IServiceCollection AddNotifications(this ").Append(Di).AppendLine("IServiceCollection services)");
			sb.AppendLine("\t\t{");
			sb.Append("\t\t\t").Append(Di).Append("Extensions.ServiceCollectionDescriptorExtensions.TryAddEnumerable(services, new ").Append(Di).Append("ServiceDescriptor(typeof(").Append(Ns).Append("INotificationCatalog), global::Kemavo.Contracts.Notifications.Generated.NotificationCatalog_").Append(assembly.SafeName).AppendLine(".Instance));");
			sb.AppendLine("\t\t\treturn services;");
			sb.AppendLine("\t\t}");
			sb.AppendLine("\t}");
			sb.AppendLine("}");
			return sb.ToString();
		}

		private static string Channels(int? value)
		{
			if (value is null)
				return "null";

			var names = new List<string>();
			if ((value.Value & 1) != 0) names.Add(Ns + "NotificationChannels.Inbox");
			if ((value.Value & 2) != 0) names.Add(Ns + "NotificationChannels.Push");
			if ((value.Value & 4) != 0) names.Add(Ns + "NotificationChannels.Credential");
			var unknown = value.Value & ~KnownChannels;
			if (unknown != 0) names.Add("(" + Ns + "NotificationChannels)" + unknown.ToString(System.Globalization.CultureInfo.InvariantCulture));
			return names.Count == 0 ? Ns + "NotificationChannels.None" : string.Join(" | ", names);
		}

		private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

		private static string LiteralOrNull(string? value) => value is null ? "null" : Literal(value);

		private static string Escape(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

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
