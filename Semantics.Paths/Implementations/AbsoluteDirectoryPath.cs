// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Paths;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Represents an absolute directory path
/// </summary>
[IsAbsolutePath]
public sealed record AbsoluteDirectoryPath : SemanticDirectoryPath<AbsoluteDirectoryPath>, IAbsoluteDirectoryPath
{
	/// <summary>
	/// Determines whether this path and <paramref name="other"/> are the same path.
	/// </summary>
	/// <param name="other">The path to compare with, or <see langword="null"/>.</param>
	/// <returns><see langword="true"/> if both are absolute directory paths with the same text; otherwise, <see langword="false"/>.</returns>
	/// <remarks>
	/// Declared explicitly, rather than left to the record's generated equality, because that would compare the
	/// private memoization fields below as well — so reading a derived property would change both equality and the
	/// hash code while leaving the text untouched, moving the instance out of its own hash bucket. A path's identity
	/// is its text. See <see href="https://github.com/ktsu-dev/Semantics/issues/265"/>.
	/// </remarks>
	public bool Equals(AbsoluteDirectoryPath? other) => base.Equals(other);

	/// <inheritdoc cref="Equals(AbsoluteDirectoryPath)"/>
	public override int GetHashCode() => base.GetHashCode();

	// Cache for expensive parent directory computation. Excluded from equality by the members above.
	private AbsoluteDirectoryPath? _cachedParent;

	/// <summary>
	/// Gets the parent directory of this absolute directory path.
	/// </summary>
	/// <value>
	/// An <see cref="AbsoluteDirectoryPath"/> representing the parent directory, or this same path when it is a
	/// root directory and therefore has no parent above it.
	/// </value>
	/// <remarks>
	/// A root is its own parent, matching how the filesystem resolves <c>/..</c> to <c>/</c> and <c>C:\..</c> to
	/// <c>C:\</c>. This keeps every value this property returns a usable absolute directory rather than an empty
	/// path, which silently reads as "no contents" when passed to the filesystem. Use <see cref="IsRoot"/>, or
	/// compare the parent against this path, to detect that walking upwards has finished.
	/// <para>
	/// <c>.</c> and <c>..</c> segments are resolved before the last segment is dropped, the same way
	/// <see cref="IsChildOf"/> resolves them, so the parent of <c>/home/user/..</c> is <c>/</c> rather than
	/// <c>/home/user</c>.
	/// </para>
	/// </remarks>
	public AbsoluteDirectoryPath Parent
	{
		get
		{
			if (_cachedParent is not null)
			{
				return _cachedParent;
			}

			string? parent = Path.GetDirectoryName(Path.GetFullPath(WeakString));
			_cachedParent = string.IsNullOrEmpty(parent)
				? this
				: Create<AbsoluteDirectoryPath>(InternedPathStrings.InternIfCommon(parent));

			return _cachedParent;
		}
	}

	// Cache for directory name
	private DirectoryName? _cachedName;

	/// <summary>
	/// Gets the name of this directory (the last component of the path).
	/// </summary>
	/// <value>A <see cref="DirectoryName"/> representing just the directory name, so <c>Parent / Name</c> is this directory again.</value>
	/// <remarks>
	/// This is the last component as written, not as resolved: the name of <c>/home/user/..</c> is <c>..</c>.
	/// Resolve the path first, for example through <see cref="Parent"/> of a child, when the directory's own
	/// name is wanted.
	/// </remarks>
	public DirectoryName Name => _cachedName ??= DirectoryName.Create<DirectoryName>(Path.GetFileName(WeakString) ?? "");

	// Cache for depth calculation, as the depth plus one so that zero means it has not been counted yet. An int is
	// stored in one piece. An int? is not, and a second thread could read its flag before its value.
	private int _cachedDepthPlusOne;

	/// <summary>
	/// Gets the depth of this directory below its root: the number of directories between the root and this one,
	/// counting this one.
	/// </summary>
	/// <value>
	/// 0 for a root such as <c>/</c> or <c>C:\</c>, 1 for <c>/home</c>, 2 for <c>/home/user</c>. <c>.</c> and
	/// <c>..</c> segments are resolved first, so <c>/home/user/..</c> has depth 1, and a trailing separator
	/// does not add a level.
	/// </value>
	/// <remarks>
	/// The depth always agrees with <see cref="Parent"/>: a path that is not a root is exactly one level deeper
	/// than its parent.
	/// </remarks>
	public int Depth
	{
		get
		{
			if (_cachedDepthPlusOne == 0)
			{
				_cachedDepthPlusOne = CalculateDepth(WeakString) + 1;
			}

			return _cachedDepthPlusOne - 1;
		}
	}

	/// <summary>
	/// Counts the segments after the root of the resolved path.
	/// </summary>
	/// <param name="path">The path to analyze.</param>
	/// <returns>The directory depth.</returns>
	private static int CalculateDepth(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return 0;
		}

		string full = Path.GetFullPath(path);
		string root = Path.GetPathRoot(full) ?? string.Empty;
		return SpanPathUtilities.CountSegments(full.AsSpan(root.Length));
	}

	/// <summary>
	/// Determines whether this directory is a root directory.
	/// </summary>
	/// <value>
	/// <see langword="true"/> if this path resolves to a root, which is exactly when <see cref="Parent"/> returns
	/// this same path; otherwise, <see langword="false"/>. <c>.</c> and <c>..</c> segments are resolved first, so
	/// <c>/home/..</c> is a root.
	/// </value>
	public bool IsRoot => ReferenceEquals(Parent, this);

	/// <summary>
	/// Creates an absolute file path for files in this directory.
	/// </summary>
	/// <param name="filePath">The file path to wrap.</param>
	/// <returns>An <see cref="AbsoluteFilePath"/> object.</returns>
	protected override IFilePath CreateFilePath(string filePath) =>
		AbsoluteFilePath.Create<AbsoluteFilePath>(filePath);

	/// <summary>
	/// Creates an absolute directory path for subdirectories in this directory.
	/// </summary>
	/// <param name="directoryPath">The directory path to wrap.</param>
	/// <returns>An <see cref="AbsoluteDirectoryPath"/> object.</returns>
	protected override IDirectoryPath CreateDirectoryPath(string directoryPath) =>
		Create<AbsoluteDirectoryPath>(directoryPath);

	/// <summary>
	/// Combines an absolute directory path with a relative directory path using the '/' operator.
	/// </summary>
	/// <param name="left">The base absolute directory path.</param>
	/// <param name="right">The relative directory path to append.</param>
	/// <returns>A new <see cref="AbsoluteDirectoryPath"/> representing the combined path.</returns>
	[SuppressMessage("Usage", "CA2225:Operator overloads have named alternates", Justification = "Path combination is the semantic meaning, not mathematical division")]
	public static AbsoluteDirectoryPath operator /(AbsoluteDirectoryPath left, RelativeDirectoryPath right)
	{
		Ensure.NotNull(left);
		Ensure.NotNull(right);

		string combinedPath = PooledStringBuilder.CombinePaths(left.WeakString, right.WeakString);
		return Create<AbsoluteDirectoryPath>(combinedPath);
	}

	/// <summary>
	/// Combines an absolute directory path with a relative file path using the '/' operator.
	/// </summary>
	/// <param name="left">The base absolute directory path.</param>
	/// <param name="right">The relative file path to append.</param>
	/// <returns>A new <see cref="AbsoluteFilePath"/> representing the combined path.</returns>
	[SuppressMessage("Usage", "CA2225:Operator overloads have named alternates", Justification = "Path combination is the semantic meaning, not mathematical division")]
	public static AbsoluteFilePath operator /(AbsoluteDirectoryPath left, RelativeFilePath right)
	{
		Ensure.NotNull(left);
		Ensure.NotNull(right);

		string combinedPath = PooledStringBuilder.CombinePaths(left.WeakString, right.WeakString);
		return AbsoluteFilePath.Create<AbsoluteFilePath>(combinedPath);
	}

	/// <summary>
	/// Combines an absolute directory path with a directory name using the '/' operator.
	/// </summary>
	/// <param name="left">The base absolute directory path.</param>
	/// <param name="right">The directory name to append.</param>
	/// <returns>A new <see cref="AbsoluteDirectoryPath"/> representing the combined path.</returns>
	[SuppressMessage("Usage", "CA2225:Operator overloads have named alternates", Justification = "Path combination is the semantic meaning, not mathematical division")]
	public static AbsoluteDirectoryPath operator /(AbsoluteDirectoryPath left, DirectoryName right)
	{
		Ensure.NotNull(left);
		Ensure.NotNull(right);

		string combinedPath = PooledStringBuilder.CombinePaths(left.WeakString, right.WeakString);
		return Create<AbsoluteDirectoryPath>(combinedPath);
	}

	/// <summary>
	/// Combines an absolute directory path with a file name using the '/' operator.
	/// </summary>
	/// <param name="left">The base absolute directory path.</param>
	/// <param name="right">The file name to append.</param>
	/// <returns>A new <see cref="AbsoluteFilePath"/> representing the combined path.</returns>
	[SuppressMessage("Usage", "CA2225:Operator overloads have named alternates", Justification = "Path combination is the semantic meaning, not mathematical division")]
	public static AbsoluteFilePath operator /(AbsoluteDirectoryPath left, FileName right)
	{
		Ensure.NotNull(left);
		Ensure.NotNull(right);

		string combinedPath = PooledStringBuilder.CombinePaths(left.WeakString, right.WeakString);
		return AbsoluteFilePath.Create<AbsoluteFilePath>(combinedPath);
	}

	/// <summary>
	/// Determines whether this directory is inside the specified parent directory.
	/// </summary>
	/// <param name="parentPath">The potential parent path to check against.</param>
	/// <returns><see langword="true"/> if this path is a child of the parent path; otherwise, <see langword="false"/>.</returns>
	/// <remarks>
	/// Both paths are normalized before comparison to handle different separator styles. Case is
	/// ignored on Windows and significant on every other platform. Every path below a filesystem
	/// root is a child of that root.
	/// </remarks>
	public bool IsChildOf(AbsoluteDirectoryPath parentPath)
	{
		Ensure.NotNull(parentPath);

		return PathContainment.IsStrictlyInside(Path.GetFullPath(WeakString), Path.GetFullPath(parentPath.WeakString));
	}

	/// <summary>
	/// Determines whether the specified child directory is inside this directory.
	/// </summary>
	/// <param name="childPath">The potential child path to check against.</param>
	/// <returns><see langword="true"/> if this path is a parent of the child path; otherwise, <see langword="false"/>.</returns>
	/// <remarks>
	/// The same check as <see cref="IsChildOf"/>, with the arguments swapped.
	/// </remarks>
	public bool IsParentOf(AbsoluteDirectoryPath childPath)
	{
		Ensure.NotNull(childPath);
		return childPath.IsChildOf(this);
	}

	/// <summary>
	/// Gets all parent directories from this directory up to the root.
	/// </summary>
	/// <returns>An enumerable of <see cref="AbsoluteDirectoryPath"/> representing all parent directories.</returns>
	public IEnumerable<AbsoluteDirectoryPath> GetAncestors()
	{
		AbsoluteDirectoryPath current = Parent;
		while (!string.IsNullOrEmpty(current.WeakString) && current != this)
		{
			yield return current;
			AbsoluteDirectoryPath next = current.Parent;
			if (next == current)
			{
				break; // Prevent infinite loop at root
			}
			current = next;
		}
	}

	/// <summary>
	/// Creates a relative directory path from this directory to another absolute directory.
	/// </summary>
	/// <param name="targetDirectory">The target directory.</param>
	/// <returns>A <see cref="RelativeDirectoryPath"/> from this directory to the target.</returns>
	public RelativeDirectoryPath GetRelativePathTo(AbsoluteDirectoryPath targetDirectory)
	{
		Ensure.NotNull(targetDirectory);
		// Use Path.GetRelativePath to compute the relative path
#if NETSTANDARD2_0
		string relativePath = PathPolyfill.GetRelativePath(WeakString, targetDirectory.WeakString);
#else
		string relativePath = Path.GetRelativePath(WeakString, targetDirectory.WeakString);
#endif
		return RelativeDirectoryPath.Create<RelativeDirectoryPath>(relativePath);
	}

	/// <summary>
	/// Converts this directory path to an absolute directory path representation.
	/// Since this is already an absolute path, returns itself.
	/// </summary>
	/// <returns>An <see cref="AbsoluteDirectoryPath"/> representing the absolute path to this directory.</returns>
	public AbsoluteDirectoryPath AsAbsolute() => this;

	/// <summary>
	/// Explicitly implements IAbsolutePath.AsAbsolute() to return the base AbsolutePath type.
	/// </summary>
	/// <returns>An <see cref="AbsolutePath"/> representing this absolute path.</returns>
	AbsolutePath IAbsolutePath.AsAbsolute() => AbsolutePath.Create<AbsolutePath>(WeakString);

	/// <summary>
	/// Converts this absolute directory path to a relative directory path using the specified base directory.
	/// </summary>
	/// <param name="baseDirectory">The base directory to make this path relative to.</param>
	/// <returns>A <see cref="RelativeDirectoryPath"/> representing the relative path from the base directory.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="baseDirectory"/> is <see langword="null"/>.</exception>
	public RelativeDirectoryPath AsRelative(AbsoluteDirectoryPath baseDirectory)
	{
		Ensure.NotNull(baseDirectory);

#if NETSTANDARD2_0
		string relativePath = PathPolyfill.GetRelativePath(baseDirectory.WeakString, WeakString);
#else
		string relativePath = Path.GetRelativePath(baseDirectory.WeakString, WeakString);
#endif
		return RelativeDirectoryPath.Create<RelativeDirectoryPath>(relativePath);
	}
}
