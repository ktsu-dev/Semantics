// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Paths;

using System;
using ktsu.Semantics.Paths;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Issue #574: a filesystem root (<c>/</c>, <c>C:\</c>) names a directory and has no file name, so it
/// is not a valid file path. Directory paths still accept it.
/// </summary>
[TestClass]
public sealed class RootFilePathTests
{
	// The root, and the root with a doubled separator, which canonicalises to the root.
	private static readonly string[] Roots =
	[
		TestPaths.Root,
		TestPaths.Root + TestPaths.Separator,
	];

	[TestMethod]
	public void AbsoluteFilePath_Create_RejectsARoot()
	{
		foreach (string root in Roots)
		{
			Assert.ThrowsExactly<ArgumentException>(() => AbsoluteFilePath.Create<AbsoluteFilePath>(root), root);
			Assert.IsFalse(AbsoluteFilePath.TryCreate(root, out _), root);
		}
	}

	[TestMethod]
	public void FilePath_Create_RejectsARoot()
	{
		foreach (string root in Roots)
		{
			Assert.ThrowsExactly<ArgumentException>(() => FilePath.Create<FilePath>(root), root);
			Assert.IsFalse(FilePath.TryCreate(root, out _), root);
		}
	}

	[TestMethod]
	public void FilePath_Create_RejectsAUncShareRootOnWindows()
	{
		if (!OperatingSystem.IsWindows())
		{
			return;
		}

		foreach (string root in new[] { @"\\server\share", @"\\server\share\" })
		{
			Assert.ThrowsExactly<ArgumentException>(() => AbsoluteFilePath.Create<AbsoluteFilePath>(root), root);
			Assert.ThrowsExactly<ArgumentException>(() => FilePath.Create<FilePath>(root), root);
		}
	}

	[TestMethod]
	public void IsRoot_IsTrueOnlyForARoot()
	{
		Assert.IsTrue(FileNameSegment.IsRoot(TestPaths.Root));
		Assert.IsFalse(FileNameSegment.IsRoot(TestPaths.Absolute("a.txt")));
		Assert.IsFalse(FileNameSegment.IsRoot(TestPaths.Relative("a", "b.txt")));
		Assert.IsFalse(FileNameSegment.IsRoot("a.txt"));
	}

	[TestMethod]
	public void FilePaths_AcceptAFileDirectlyUnderTheRoot()
	{
		string file = TestPaths.Absolute("a.txt");
		Assert.AreEqual(file, AbsoluteFilePath.Create<AbsoluteFilePath>(file).WeakString);
		Assert.AreEqual(file, FilePath.Create<FilePath>(file).WeakString);
	}

	[TestMethod]
	public void AbsoluteDirectoryPath_Create_StillAcceptsTheRoot() =>
		Assert.AreEqual(TestPaths.Root, AbsoluteDirectoryPath.Create<AbsoluteDirectoryPath>(TestPaths.Root).WeakString);
}
