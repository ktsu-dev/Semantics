// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Paths;

using System;
using System.IO;
using ktsu.Semantics.Strings;

/// <summary>
/// Validates that a string represents a valid filename: it contains only valid filename characters, is
/// not <c>.</c> or <c>..</c>, which name the current and parent directory on every platform, and is no
/// longer than a file system stores.
/// </summary>
/// <remarks>
/// The length limit is 255 UTF-16 code units on Windows and 255 bytes of UTF-8 on Linux and macOS. It
/// applies on every platform, unlike the Windows-only length limit on a whole path in
/// <see cref="IsPathAttribute"/>, because no platform's common file systems store a longer name.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class IsFileNameAttribute : NativeSemanticStringValidationAttribute
{
	/// <summary>
	/// Creates the validation adapter for filename validation.
	/// </summary>
	/// <returns>A validation adapter for filename strings</returns>
	protected override ValidationAdapter CreateValidator() => new FileNameValidator();

	/// <summary>
	/// Validation adapter for filename strings.
	/// </summary>
	private sealed class FileNameValidator : ValidationAdapter
	{
		private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

		/// <summary>
		/// Validates that a filename string contains only valid filename characters.
		/// </summary>
		/// <param name="value">The string value to validate</param>
		/// <returns>A validation result indicating success or failure</returns>
		protected override ValidationResult ValidateValue(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return ValidationResult.Success();
			}

			if (FileNameSegment.IsDotSegment(value))
			{
				return ValidationResult.Failure(FileNameSegment.DotSegmentError);
			}

			if (FileNameSegment.IsTooLong(value))
			{
				return ValidationResult.Failure(FileNameSegment.TooLongError);
			}

			// Use span-based search for invalid characters
#if NETSTANDARD2_0
			bool hasInvalidChars = value.IndexOfAny(InvalidFileNameChars) != -1;
#else
			ReadOnlySpan<char> valueSpan = value.AsSpan();
			bool hasInvalidChars = valueSpan.IndexOfAny(InvalidFileNameChars) != -1;
#endif
			return hasInvalidChars
				? ValidationResult.Failure("The filename contains invalid characters.")
				: ValidationResult.Success();
		}
	}
}
