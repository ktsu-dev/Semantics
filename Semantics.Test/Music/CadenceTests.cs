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

	// #549: a chromatic chord arriving on V is a half cadence; only the arrival must be diatonic.
	[TestMethod]
	[DataRow("4/4 C Ab7 G C", DisplayName = "Ger+6 to V")]
	[DataRow("4/4 C Db G7 C", DisplayName = "Neapolitan to V")]
	[DataRow("4/4 C F#dim7 G C", DisplayName = "vii°7/V to V")]
	[DataRow("4/4 C Ab G C", DisplayName = "borrowed bVI to V")]
	public void Cadences_ChromaticChordArrivingOnV_IsHalfThenAuthentic(string progression)
	{
		System.Collections.Generic.IReadOnlyList<CadenceInstance> cadences = Progression.Parse(progression).Cadences(CMajor);
		Assert.HasCount(2, cadences);
		Assert.AreEqual(Cadence.Half, cadences[0].Type);
		Assert.AreEqual(2, cadences[0].Index);
		Assert.AreEqual(Cadence.Authentic, cadences[1].Type);
		Assert.AreEqual(3, cadences[1].Index);
	}

	[TestMethod]
	public void Cadences_ChromaticChordArrivingOnV_InOtherKeys()
	{
		System.Collections.Generic.IReadOnlyList<CadenceInstance> dMajor =
			Progression.Parse("4/4 D Bb7 A").Cadences(Key.Parse("D major"));
		Assert.HasCount(1, dMajor);
		Assert.AreEqual(Cadence.Half, dMajor[0].Type);
		Assert.AreEqual(2, dMajor[0].Index);

		System.Collections.Generic.IReadOnlyList<CadenceInstance> aMinor =
			Progression.Parse("4/4 Am Bb E7 Am").Cadences(Key.Parse("A minor"));
		Assert.HasCount(2, aMinor);
		Assert.AreEqual(Cadence.Half, aMinor[0].Type);
		Assert.AreEqual(Cadence.Authentic, aMinor[1].Type);
	}

	[TestMethod]
	public void Cadences_ChromaticSourceOnlyEverMakesAHalfCadence()
	{
		// bII to I is not plagal or authentic, and a chromatic arrival is never a cadence.
		Assert.IsEmpty(Progression.Parse("4/4 C Db C").Cadences(CMajor));

		// #357: a held dominant is still one half cadence.
		System.Collections.Generic.IReadOnlyList<CadenceInstance> held = Progression.Parse("4/4 C G G").Cadences(CMajor);
		Assert.HasCount(1, held);
		Assert.AreEqual(Cadence.Half, held[0].Type);
	}

	[TestMethod]
	public void CadenceInstance_Create_RejectsNegativeIndex() =>
		_ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CadenceInstance.Create(-1, Cadence.Authentic));
}
