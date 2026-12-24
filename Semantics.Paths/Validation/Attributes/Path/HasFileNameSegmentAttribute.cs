// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Paths;

using System;
using System.IO;
#if !NET5_0_OR_GREATER
using System.Runtime.InteropServices;
#endif
using System.Text;
using ktsu.Semantics.Strings;

/// <summary>
/// Validates that a file path's final segment can be a file name: it is not <c>.</c> or <c>..</c>, it is
/// no longer than a file system stores, and the path is not a filesystem root such as <c>/</c>,
/// <c>C:\</c> or <c>\\server\share</c>.
/// </summary>
/// <remarks>
/// A path ending in <c>.</c> or <c>..</c> names a directory, so typing it as a file would let
/// <c>dir / FileName.Create("..")</c> escape <c>dir</c>, and the extension members would read the
/// dots as an extension separator. A root has no final segment at all, so typing it as a file would give
/// it an empty <see cref="FileName"/> and an empty directory. Applied to every file path type through
/// <see cref="SemanticFilePath{TDerived}"/>, so a valid file path always has a valid <see cref="FileName"/>.
/// Directory paths are unaffected: a directory may legitimately be named <c>..</c>.
/// The length limit is the one in <see cref="FileNameSegment.MaxLength"/>. It applies on every platform,
/// unlike the Windows-only length limit on a whole path in <see cref="IsPathAttribute"/>, because no
/// platform's common file systems store a longer name.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
internal sealed class HasFileNameSegmentAttribute : NativeSemanticStringValidationAttribute
{
	/// <summary>
	/// Creates the validation adapter for a file path's final segment.
	/// </summary>
	/// <returns>A validation adapter for file paths</returns>
	protected override ValidationAdapter CreateValidator() => new FileNameSegmentValidator();

	/// <summary>
	/// Validation adapter for a file path's final segment.
	/// </summary>
	private sealed class FileNameSegmentValidator : ValidationAdapter
	{
		/// <summary>
		/// Validates that the segment after the last directory separator is not empty, <c>.</c> or <c>..</c>,
		/// and that the value is not a filesystem root.
		/// </summary>
		/// <param name="value">The string value to validate</param>
		/// <returns>A validation result indicating success or failure</returns>
		protected override ValidationResult ValidateValue(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return ValidationResult.Success();
			}

			string segment = value.Substring(value.LastIndexOfAny(['/', '\\']) + 1);
			if (FileNameSegment.IsDotSegment(segment))
			{
				return ValidationResult.Failure(FileNameSegment.DotSegmentError);
			}

			if (segment.Length == 0 || FileNameSegment.IsRoot(value))
			{
				return ValidationResult.Failure(FileNameSegment.RootError);
			}

			return FileNameSegment.IsTooLong(segment)
				? ValidationResult.Failure(FileNameSegment.TooLongError)
				: ValidationResult.Success();
		}
	}
}

/// <summary>
/// The rule shared by <see cref="IsFileNameAttribute"/> and <see cref="HasFileNameSegmentAttribute"/>.
/// </summary>
internal static class FileNameSegment
{
	/// <summary>
	/// The error reported for a file name of <c>.</c> or <c>..</c>.
	/// </summary>
	internal const string DotSegmentError = "A file name cannot be \".\" or \"..\", which name a directory.";

	/// <summary>
	/// Checks whether a segment is <c>.</c> or <c>..</c>.
	/// </summary>
	/// <param name="segment">The segment to check.</param>
	/// <returns><see langword="true"/> if the segment is <c>.</c> or <c>..</c>; otherwise, <see langword="false"/>.</returns>
	internal static bool IsDotSegment(string segment) => segment is "." or "..";

	/// <summary>
	/// The error reported for a file path that is a filesystem root.
	/// </summary>
	internal const string RootError = "A file path cannot be a filesystem root, which names a directory.";

	/// <summary>
	/// Checks whether a path is a filesystem root with no segment after it, such as <c>\\server\share</c>
	/// on Windows, whose final segment is not empty.
	/// </summary>
	/// <param name="path">The path to check.</param>
	/// <returns><see langword="true"/> if the path is its own root; otherwise, <see langword="false"/>.</returns>
	internal static bool IsRoot(string path) =>
		Path.IsPathRooted(path) && string.Equals(Path.GetPathRoot(path), path, StringComparison.Ordinal);

	/// <summary>
	/// The longest file name the common file systems store: 255 UTF-16 code units on NTFS and exFAT, and
	/// 255 bytes of UTF-8 on ext4, XFS, Btrfs and APFS.
	/// </summary>
	internal const int MaxLength = 255;

	/// <summary>
	/// The error reported for a file name longer than <see cref="MaxLength"/>.
	/// </summary>
	internal const string TooLongError = "A file name cannot be longer than 255 UTF-16 code units on Windows, or 255 bytes of UTF-8 on other platforms.";

	// A UTF-16 code unit is at most three bytes of UTF-8, so a name this short fits whatever it holds.
	private const int MaxLengthWithoutCounting = MaxLength / 3;

	private static readonly bool IsWindows =
#if NET5_0_OR_GREATER
		OperatingSystem.IsWindows();
#else
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
#endif

	/// <summary>
	/// Checks whether a segment is longer than the host platform's file systems store.
	/// </summary>
	/// <param name="segment">The segment to check.</param>
	/// <returns><see langword="true"/> if the segment is too long to be a file name; otherwise, <see langword="false"/>.</returns>
	internal static bool IsTooLong(string segment) => IsTooLong(segment, IsWindows);

	/// <summary>
	/// Checks whether a segment is longer than a platform's file systems store. Windows counts a name in
	/// UTF-16 code units and Linux and macOS count it in bytes, so the same name can fit one and not the other.
	/// </summary>
	/// <param name="segment">The segment to check.</param>
	/// <param name="isWindows">Whether to count the way Windows does.</param>
	/// <returns><see langword="true"/> if the segment is too long to be a file name; otherwise, <see langword="false"/>.</returns>
	internal static bool IsTooLong(string segment, bool isWindows) =>
		segment.Length > MaxLength
		|| (!isWindows && segment.Length > MaxLengthWithoutCounting && Encoding.UTF8.GetByteCount(segment) > MaxLength);
}
