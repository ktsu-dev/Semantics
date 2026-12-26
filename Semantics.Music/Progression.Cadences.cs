// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Music;

using System.Collections.Generic;

public sealed partial record Progression
{
	/// <summary>Detects cadences from the scale-degree motion of each adjacent chord pair in a key.</summary>
	/// <param name="key">The key to analyze against.</param>
	/// <returns>The cadences found, in order; empty when none are present.</returns>
	/// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is null.</exception>
	public IReadOnlyList<CadenceInstance> Cadences(Key key)
	{
		Ensure.NotNull(key);
		List<CadenceInstance> result = [];
		Scale scale = key.AnalysisScale;
		for (int i = 0; i + 1 < Chords.Count; i++)
		{
			ScaleDegree from = scale.DegreeOf(Chords[i].Chord.Root);
			ScaleDegree to = scale.DegreeOf(Chords[i + 1].Chord.Root);
			// A cadence arrives on a diatonic chord. Only the half cadence accepts any chord before
			// it: augmented sixths, the Neapolitan, vii°7/V and a borrowed bVI all arrive on V, while
			// authentic, plagal and deceptive cadences need a diatonic V or IV to come from (#549).
			if (to.Alteration != 0)
			{
				continue;
			}

			Cadence? cadence = from.Alteration == 0
				? Classify(from.Degree, to.Degree)
				: to.Degree == 5 ? Cadence.Half : null;
			if (cadence is Cadence value)
			{
				result.Add(CadenceInstance.Create(i + 1, value));
			}
		}

		return result;
	}

	private static Cadence? Classify(int from, int to) => (from, to) switch
	{
		(5, 1) => Cadence.Authentic,
		(5, 6) => Cadence.Deceptive,
		(4, 1) => Cadence.Plagal,

		// V to V prolongs the dominant rather than arriving on it, so a held dominant is one half
		// cadence where it arrives, not one per bar.
		(5, 5) => null,
		(_, 5) => Cadence.Half,
		_ => null,
	};
}
