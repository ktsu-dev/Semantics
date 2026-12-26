// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Paths;

using System;
using ktsu.Semantics.Paths;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// No common file system stores a file name longer than 255: UTF-16 code units on Windows, bytes of UTF-8
/// on Linux and macOS. A longer name is refused on every platform, as a file name and as a file path's
/// final segment, so a save dialog or an importer learns it before the write fails.
/// </summary>
[TestClass]
public class FileNameLengthTests
{
	/// <summary>100 three-byte characters and an extension: 104 UTF-16 code units and 304 bytes of UTF-8.</summary>
	private static readonly string MultiByteName = new string('\u6F22', 100) + ".txt";

	private static string NameOfLength(int length) => new string('n', length - 4) + ".txt";

	[TestMethod]
	public void FileName_Create_AcceptsANameOfExactlyTheLimit()
	{
		string name = NameOfLength(255);

		Assert.AreEqual(name, FileName.Create<FileName>(name).WeakString);
	}

	[TestMethod]
	[DataRow(256)]
	[DataRow(304)]
	public void FileName_Create_RejectsANameLongerThanTheLimit(int length)
	{
		string name = NameOfLength(length);

		Assert.ThrowsExactly<ArgumentException>(() => FileName.Create<FileName>(name));
		Assert.IsFalse(FileName.TryCreate(name, out FileName? result));
		Assert.IsNull(result);
	}

	[TestMethod]
	public void FilePath_Create_RejectsAFinalSegmentLongerThanTheLimit()
	{
		string name = NameOfLength(256);

		foreach (string path in new[] { name, "dir/" + name })
		{
			Assert.ThrowsExactly<ArgumentException>(() => RelativeFilePath.Create<RelativeFilePath>(path), path);
			Assert.IsFalse(RelativeFilePath.TryCreate(path, out _), path);
			Assert.IsFalse(FilePath.TryCreate(path, out _), path);
		}

		Assert.IsFalse(AbsoluteFilePath.TryCreate(TestPaths.Absolute("dir", name), out _));
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
	[TestCategory("OS-Specific")]
	public void FileName_Create_OffWindows_CountsBytesRatherThanCharacters()
	{
		// 83 three-byte characters and an extension: 253 bytes, inside the limit.
		string fits = new string('\u6F22', 83) + ".txt";

		Assert.IsFalse(FileName.TryCreate(MultiByteName, out _));
		Assert.AreEqual(fits, FileName.Create<FileName>(fits).WeakString);
	}

	[TestMethod]
	[OSCondition(OperatingSystems.Windows)]
	[TestCategory("OS-Specific")]
	public void FileName_Create_OnWindows_CountsCodeUnitsRatherThanBytes() =>
		Assert.AreEqual(MultiByteName, FileName.Create<FileName>(MultiByteName).WeakString);

	/// <summary>The same name fits one platform's rule and not the other's, whichever host runs the test.</summary>
	[TestMethod]
	public void IsTooLong_AppliesEachPlatformsOwnCount()
	{
		Assert.IsFalse(FileNameSegment.IsTooLong(MultiByteName, isWindows: true));
		Assert.IsTrue(FileNameSegment.IsTooLong(MultiByteName, isWindows: false));
	}

	/// <summary>
	/// The limit is on the name, not the path. Linux and macOS still take a path far longer than 255
	/// characters when each name in it fits.
	/// </summary>
	[TestMethod]
	[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
	[TestCategory("OS-Specific")]
	public void RelativeFilePath_OffWindows_AcceptsALongPathWhoseNameFits()
	{
		string path = string.Concat(System.Linq.Enumerable.Repeat("dir/", 30)) + NameOfLength(255);

		Assert.IsTrue(RelativeFilePath.TryCreate(path, out RelativeFilePath? result));
		Assert.AreEqual(path, result!.WeakString);
	}
}
