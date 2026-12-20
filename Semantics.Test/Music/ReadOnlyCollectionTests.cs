// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Music;

using System.Collections.Generic;

using ktsu.Semantics.Music;

/// <summary>
/// The Music types are immutable, so none of their list properties may hand out a backing collection that a
/// cast to <see cref="IList{T}"/> can write to (#530). <see cref="Mode.Intervals"/> was the shared static shape
/// table, so one write turned every major mode lydian for the whole process.
/// </summary>
[TestClass]
public class ReadOnlyCollectionTests
{
	private static readonly int[] MajorShape = [0, 2, 4, 5, 7, 9, 11];

	[TestMethod]
	public void ModeIntervals_RefusesAWriteAndKeepsTheSharedShape()
	{
		IList<int> intervals = (IList<int>)Mode.Major.Intervals;

		Assert.ThrowsExactly<NotSupportedException>(() => intervals[3] = 6);
		Assert.ThrowsExactly<NotSupportedException>(intervals.Clear);
		CollectionAssert.AreEqual(MajorShape, Mode.Parse("major").Intervals.ToArray());
	}

	[TestMethod]
	public void ProgressionChords_RefusesAWrite()
	{
		Progression progression = Progression.Parse("4/4  C F G C");
		IList<ChordEvent> chords = (IList<ChordEvent>)progression.Chords;

		Assert.ThrowsExactly<NotSupportedException>(chords.Clear);
		Assert.AreEqual(4, progression.Chords.Count);
		Assert.AreEqual(progression, Progression.Parse(progression.ToString()));
	}

	[TestMethod]
	public void ArrangementSections_RefusesAWrite()
	{
		Section verse = Section.Create(SectionType.Verse, Progression.Parse("4/4  C F G C"));
		Arrangement arrangement = Arrangement.Create(Key.Parse("C major"), [verse, verse]);
		IList<Section> sections = (IList<Section>)arrangement.Sections;

		Assert.ThrowsExactly<NotSupportedException>(sections.Clear);
		Assert.AreEqual(2, arrangement.Sections.Count);
	}

	[TestMethod]
	public void FormLetters_RefusesAWrite_WhenExtractedFromAnArrangement()
	{
		Section verse = Section.Create(SectionType.Verse, Progression.Parse("4/4  C F G C"));
		Section chorus = Section.Create(SectionType.Chorus, Progression.Parse("4/4  F G C C"));
		Form form = Arrangement.Create(Key.Parse("C major"), [verse, chorus, verse]).Form;
		IList<char> letters = (IList<char>)form.Letters;

		Assert.ThrowsExactly<NotSupportedException>(letters.Clear);
		Assert.AreEqual("ABA", new string([.. form.Letters]));
	}

	[TestMethod]
	public void FormLetters_RefusesAWrite_WhenParsed()
	{
		Form form = Form.Parse("AABA");
		IList<char> letters = (IList<char>)form.Letters;

		Assert.ThrowsExactly<NotSupportedException>(letters.Clear);
		Assert.AreEqual("AABA", new string([.. form.Letters]));
	}
}
