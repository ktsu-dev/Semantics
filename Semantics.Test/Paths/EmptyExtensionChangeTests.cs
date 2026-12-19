// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Paths;

using ktsu.Semantics.Paths;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Issue #573: the empty <see cref="FileExtension"/> means "no extension", so changing a path's
/// extension to it removes the extension instead of appending a lone dot.
/// </summary>
[TestClass]
public sealed class EmptyExtensionChangeTests
{
	private static FileExtension None => FileExtension.Create<FileExtension>("");

	// Iterated inside each test rather than passed through [DataRow]: a public test method taking a
	// string trips CA1062.
	private static readonly string[] RelativeFiles =
	[
		TestPaths.Relative("src", "Makefile"),
		TestPaths.Relative(".bashrc"),
		TestPaths.Relative("a.txt"),
		TestPaths.Relative("dir", "a.tar.gz"),
	];

	private static readonly string[] AbsoluteFiles =
	[
		TestPaths.Absolute("src", "Makefile"),
		TestPaths.Absolute("home", "u", ".bashrc"),
		TestPaths.Absolute("a.txt"),
		TestPaths.Absolute("dir", "a.tar.gz"),
	];

	[TestMethod]
	public void RelativeFilePath_ChangeExtensionToOwnExtension_IsUnchanged()
	{
		foreach (string value in RelativeFiles)
		{
			RelativeFilePath path = RelativeFilePath.Create<RelativeFilePath>(value);
			Assert.AreEqual(path, path.ChangeExtension(path.FileExtension), value);
		}
	}

	[TestMethod]
	public void AbsoluteFilePath_ChangeExtensionToOwnExtension_IsUnchanged()
	{
		foreach (string value in AbsoluteFiles)
		{
			AbsoluteFilePath path = AbsoluteFilePath.Create<AbsoluteFilePath>(value);
			Assert.AreEqual(path, path.ChangeExtension(path.FileExtension), value);
		}
	}

	[TestMethod]
	public void ChangeExtensionToEmpty_RemovesExtension()
	{
		Assert.AreEqual(TestPaths.Relative("a"), RelativeFilePath.Create<RelativeFilePath>(TestPaths.Relative("a.txt")).ChangeExtension(None).WeakString);
		Assert.AreEqual(TestPaths.Absolute("a"), AbsoluteFilePath.Create<AbsoluteFilePath>(TestPaths.Absolute("a.txt")).ChangeExtension(None).WeakString);
	}

	[TestMethod]
	public void ChangeExtensionToEmpty_LeavesExtensionlessNamesAlone()
	{
		Assert.AreEqual(TestPaths.Relative("src", "Makefile"), RelativeFilePath.Create<RelativeFilePath>(TestPaths.Relative("src", "Makefile")).ChangeExtension(None).WeakString);
		Assert.AreEqual(TestPaths.Absolute("home", "u", ".bashrc"), AbsoluteFilePath.Create<AbsoluteFilePath>(TestPaths.Absolute("home", "u", ".bashrc")).ChangeExtension(None).WeakString);
	}
}
