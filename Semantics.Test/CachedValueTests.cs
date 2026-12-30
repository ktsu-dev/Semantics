// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using ktsu.Semantics.Color;
using ktsu.Semantics.Music;
using ktsu.Semantics.Paths;
using ktsu.Semantics.Quantities;
using ktsu.Semantics.Strings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// A value worked out at its first read has to be stored in one piece, because another thread can be
/// reading it for the first time too.
/// </summary>
/// <remarks>
/// A <see cref="Nullable{T}"/> field is written in two: the flag that says it holds a value, and the
/// value. A thread that reads between them is told there is a value and gets zero. The window is a few
/// instructions wide, about one read in ten thousand when four threads race for a physical
/// constant, so racing threads here would pass nearly every time with the fault in place. These look at
/// the fields instead. The backing field of an automatic property is left out, since nothing fills one on
/// a read.
/// </remarks>
[TestClass]
public sealed class CachedValueTests
{
	private const BindingFlags AnyField =
		BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

	private static readonly Assembly[] Libraries =
	[
		typeof(PhysicalConstants).Assembly,
		typeof(AbsoluteDirectoryPath).Assembly,
		typeof(SemanticString<>).Assembly,
		typeof(Color).Assembly,
		typeof(Chord).Assembly,
	];

	[TestMethod]
	public void NoFieldFilledLater_IsStoredInTwoPieces()
	{
		IEnumerable<string> torn = Libraries
			.SelectMany(library => library.GetTypes())
			.Where(type => type.Namespace?.StartsWith("ktsu.", StringComparison.Ordinal) is true)
			.SelectMany(type => type.GetFields(AnyField))
			.Where(field => !field.IsInitOnly && !field.IsLiteral && !field.IsDefined(typeof(CompilerGeneratedAttribute)) && IsNullableValue(field.FieldType))
			.Select(field => $"{field.DeclaringType}.{field.Name}");

		Assert.AreEqual(string.Empty, string.Join(Environment.NewLine, torn));
	}

	private static bool IsNullableValue(Type type) =>
		type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>);
}
