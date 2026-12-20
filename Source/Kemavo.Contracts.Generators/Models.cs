using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace System.Runtime.CompilerServices
{
	/// <summary>Lets records with init accessors compile on .NET Standard 2.0.</summary>
	internal static class IsExternalInit
	{
	}
}

namespace Kemavo.Contracts.Generators
{
	/// <summary>An immutable array compared by its items, so the incremental pipeline can cache models.</summary>
	internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IEnumerable<T>
		where T : IEquatable<T>
	{
		private readonly ImmutableArray<T> _items;

		public EquatableArray(ImmutableArray<T> items) => _items = items;

		public ImmutableArray<T> Items => _items.IsDefault ? ImmutableArray<T>.Empty : _items;

		public bool Equals(EquatableArray<T> other) => Items.SequenceEqual(other.Items);

		public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

		public override int GetHashCode()
		{
			var hash = 17;
			foreach (var item in Items)
				hash = unchecked((hash * 31) + (item?.GetHashCode() ?? 0));
			return hash;
		}

		public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	/// <summary>A source location that can be cached and turned back into a <see cref="Location"/>.</summary>
	internal sealed record LocationInfo(string FilePath, TextSpan Span, LinePositionSpan LineSpan)
	{
		public Location ToLocation() => Location.Create(FilePath, Span, LineSpan);

		public static LocationInfo From(Location? location)
		{
			if (location is null || location.SourceTree is null)
				return new LocationInfo(string.Empty, default, default);

			return new LocationInfo(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);
		}

		/// <summary>Declaration order: by file path, then by position in the file.</summary>
		public int CompareTo(LocationInfo other)
		{
			var byFile = string.CompareOrdinal(FilePath, other.FilePath);
			return byFile != 0 ? byFile : Span.Start.CompareTo(other.Span.Start);
		}
	}

	/// <summary>A diagnostic found while reading a declaration, reported later.</summary>
	internal sealed record Problem(string Id, LocationInfo Location, string Argument);

	/// <summary>A type around a group, outermost first, the group itself last.</summary>
	internal sealed record EnclosingType(string Name, string Keyword, bool IsStatic);

	/// <summary>A class marked [NotificationGroup].</summary>
	internal sealed record GroupModel(
		string Id,
		string Display,
		string? ParentId,
		string Namespace,
		EquatableArray<EnclosingType> Chain,
		string Name,
		string Title,
		string? Description,
		int? Channels,
		int? Configurable,
		int Locked,
		string? Lifetime,
		bool LifetimeSet,
		int? Priority,
		int Order,
		LocationInfo Location,
		bool CanEmit,
		EquatableArray<Problem> Problems);

	/// <summary>A class marked [Notification].</summary>
	internal sealed record NotificationModel(
		string Id,
		string Display,
		string ClassName,
		string ContainingId,
		bool InGroup,
		string Name,
		string Title,
		string Template,
		string Link,
		string? Collapsed,
		string? Icon,
		string? Description,
		string? Lifetime,
		bool LifetimeSet,
		int? Priority,
		int? Channels,
		int? Configurable,
		int Locked,
		int Order,
		LocationInfo Location,
		bool CanEmit,
		EquatableArray<Problem> Problems);

	/// <summary>A non-abstract class deriving from NotificationAudience.</summary>
	internal sealed record AudienceModel(string Id, bool CanEmit, EquatableArray<Problem> Problems);

	/// <summary>What the generator needs to know about the compilation itself.</summary>
	internal sealed record AssemblyModel(string Name, string SafeName, bool HasDependencyInjection);
}
