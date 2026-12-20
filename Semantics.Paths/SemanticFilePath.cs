// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Paths;

/// <summary>
/// Base class for file paths (paths that represent files)
/// </summary>
[HasFileNameSegment]
public abstract record SemanticFilePath<TDerived> : SemanticPath<TDerived>
	where TDerived : SemanticFilePath<TDerived>
{
	/// <summary>
	/// Gets the file extension including the leading period, or empty if no extension.
	/// </summary>
	/// <remarks>
	/// Only the file-name segment is searched, so a dot in a directory name (<c>./notes.txt</c>,
	/// <c>/opt/app.v2/README</c>) is never mistaken for an extension. Leading dots in the file name
	/// mark a dotfile rather than an extension: <c>.bashrc</c> and <c>..hidden</c> have no extension,
	/// <c>.config.json</c> has <c>.json</c>, and a name made only of dots, such as <c>...</c>, has none.
	/// </remarks>
	public FileExtension FileExtension
	{
		get
		{
			string path = WeakString;
			int nameStart = FileNameStart(path);

			// A leading dot of the name, or a dot before it, is not an extension; neither is a trailing dot
			int lastDotIndex = path.LastIndexOf('.');
			if (lastDotIndex < FirstNonDotOfName(path, nameStart) || lastDotIndex == path.Length - 1)
			{
				return FileExtension.Create<FileExtension>("");
			}

			return FileExtension.Create<FileExtension>(path.AsSpan(lastDotIndex));
		}
	}

	/// <summary>
	/// Gets all trailing period-delimited segments including the leading period, or empty if no extensions.
	/// </summary>
	/// <remarks>
	/// Follows the same rules as <see cref="FileExtension"/>: only the file-name segment is searched,
	/// leading dots in the file name are not an extension, so <c>.bashrc</c> and <c>...</c> have none, and
	/// trailing dots are not part of one, so <c>report.</c> and <c>b..</c> have none and <c>archive.tar.</c>
	/// and <c>archive.tar..</c> have <c>.tar</c>.
	/// </remarks>
	public FileExtension FullFileExtension
	{
		get
		{
			string path = WeakString;
			int nameStart = FileNameStart(path);

			// Trailing dots are not an extension, as FileExtension treats one
			int end = path.Length;
			while (end - 1 > nameStart && path[end - 1] == '.')
			{
				end--;
			}

			// Skip the name's leading dots, so a dotfile's leading dot is not taken as an extension
			int searchStart = FirstNonDotOfName(path, nameStart);
			int firstDotIndex = searchStart < end ? path.IndexOf('.', searchStart, end - searchStart) : -1;
			if (firstDotIndex == -1)
			{
				return FileExtension.Create<FileExtension>("");
			}

			return FileExtension.Create<FileExtension>(path.AsSpan(firstDotIndex, end - firstDotIndex));
		}
	}

	/// <summary>
	/// Returns the index of the first character of the file-name segment of <paramref name="path"/>.
	/// </summary>
	/// <param name="path">The path to inspect.</param>
	/// <returns>The index just past the last directory separator, or 0 if there is none.</returns>
	private static int FileNameStart(string path) => path.LastIndexOfAny(['/', '\\']) + 1;

	/// <summary>
	/// Returns the index of the first character of the file name that is not a dot.
	/// </summary>
	/// <param name="path">The path to inspect.</param>
	/// <param name="nameStart">The index of the first character of the file-name segment.</param>
	/// <returns>The index of that character, or the length of <paramref name="path"/> if the name is only dots.</returns>
	private static int FirstNonDotOfName(string path, int nameStart)
	{
		int index = nameStart;
		while (index < path.Length && path[index] == '.')
		{
			index++;
		}

		return index;
	}

	/// <summary>
	/// Gets the path with its <see cref="FileExtension"/> removed, so a dotfile such as <c>.bashrc</c>,
	/// which has no extension, keeps its whole name. A trailing dot after the name (<c>file.</c>) is
	/// removed too, as <see cref="Path.ChangeExtension(string, string)"/> removes it, unless the name is
	/// made only of dots: <c>...</c> keeps its whole name, since <c>..</c> is not a file name.
	/// </summary>
	private protected string WeakStringWithoutExtension
	{
		get
		{
			string path = WeakString;
			int length = path.Length - FileExtension.WeakString.Length;
			int nameStart = FileNameStart(path);
			if (length == path.Length && length - 1 > nameStart && path[length - 1] == '.' && FirstNonDotOfName(path, nameStart) < path.Length)
			{
				length--;
			}

			return path.Substring(0, length);
		}
	}

	/// <summary>
	/// Gets the path with its <see cref="FileExtension"/> replaced by <paramref name="newExtension"/>, or
	/// with <paramref name="newExtension"/> appended when the path has none, as a dotfile does.
	/// </summary>
	/// <param name="newExtension">
	/// The new extension, with or without its leading period. The empty extension means "no extension",
	/// as <see cref="FileExtension"/> returns for <c>Makefile</c>, so it removes the extension.
	/// </param>
	/// <returns>The path with the new extension.</returns>
	private protected string WeakStringWithExtension(FileExtension newExtension)
	{
		Ensure.NotNull(newExtension);

		string extension = newExtension.WeakString;
		if (extension.Length == 0)
		{
			return WeakStringWithoutExtension;
		}

		return extension[0] == '.'
			? WeakStringWithoutExtension + extension
			: $"{WeakStringWithoutExtension}.{extension}";
	}

	/// <summary>
	/// Gets the filename portion of the path
	/// </summary>
	public FileName FileName => FileName.Create<FileName>(Path.GetFileName(WeakString));

	/// <summary>
	/// Gets the directory portion of the path
	/// </summary>
	/// <remarks>A bare file name's directory is the starting directory, written <c>.</c>.</remarks>
	public DirectoryPath DirectoryPath => DirectoryPath.Create<DirectoryPath>(Path.GetDirectoryName(WeakString) switch
	{
		"" => ".",
		var directory => directory ?? "",
	});
}
