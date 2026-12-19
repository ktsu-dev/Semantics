// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Music;

using ktsu.Semantics.Music;

[TestClass]
public class CadenceTests
{
	private static Key CMajor => Key.Create(PitchClass.Create(0), Mode.Major);

	[TestMethod]
	public void Cadences_DetectsAuthentic()
	{
		System.Collections.Generic.IReadOnlyList<CadenceInstance> cadences =
			Progression.Parse("4/4  G | C").Cadences(CMajor);
		Assert.HasCount(1, cadences);
		Assert.AreEqual(Cadence.Authentic, cadences[0].Type);
		Assert.AreEqual(1, cadences[0].Index);
	}

	[TestMethod]
	public void Cadences_DetectsPlagalHalfAndDeceptive()
	{
		Assert.AreEqual(Cadence.Plagal, Progression.Parse("4/4  F | C").Cadences(CMajor)[0].Type);
		Assert.AreEqual(Cadence.Half, Progression.Parse("4/4  C | G").Cadences(CMajor)[0].Type);
		Assert.AreEqual(Cadence.Deceptive, Progression.Parse("4/4  G | Am").Cadences(CMajor)[0].Type);
	}

	[TestMethod]
	public void Cadences_ReportsNoneForNonCadentialMotion()
	{
		System.Collections.Generic.IReadOnlyList<CadenceInstance> cadences =
			Progression.Parse("4/4  C | Am").Cadences(CMajor);
		Assert.IsEmpty(cadences);
	}

	[TestMethod]
	[DataRow("4/4 C Ab7 G C")]
	[DataRow("4/4 C Db G7 C")]
	[DataRow("4/4 C F#dim7 G C")]
	public void Cadences_DetectsHalfAfterAChromaticPredecessor(string progression)
	{
		System.Collections.Generic.IReadOnlyList<CadenceInstance> cadences =
			Progression.Parse(progression).Cadences(CMajor);
		Assert.HasCount(2, cadences);
		Assert.AreEqual(Cadence.Half, cadences[0].Type);
		Assert.AreEqual(2, cadences[0].Index);
		Assert.AreEqual(Cadence.Authentic, cadences[1].Type);
		Assert.AreEqual(3, cadences[1].Index);
	}

	[TestMethod]
	public void Cadences_DoesNotCountRepeatedDominantsOrChromaticMotionToTonic()
	{
		Assert.HasCount(1, Progression.Parse("4/4 C G G").Cadences(CMajor));
		Assert.IsEmpty(Progression.Parse("4/4 C Db C").Cadences(CMajor));
	}

	[TestMethod]
	public void CadenceInstance_Create_RejectsNegativeIndex() =>
		_ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CadenceInstance.Create(-1, Cadence.Authentic));
}
