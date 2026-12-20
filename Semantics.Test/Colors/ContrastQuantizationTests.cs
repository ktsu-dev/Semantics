// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Colors;

using System.Collections.Generic;

using ktsu.Semantics.Color;

/// <summary>
/// Tests that a color <see cref="Color.AdjustForContrast"/> returns still meets the target once written as
/// hex or bytes (#522). The search used to stop exactly on the threshold, so 8-bit rounding dropped about half
/// its results back below it.
/// </summary>
[TestClass]
public class ContrastQuantizationTests
{
	[TestMethod]
	public void AdjustForContrast_ChangesTheHexOfAColorThatFailsByLessThanAByteStep()
	{
		Color fg = Color.FromHex("#A7E058");
		Color bg = Color.FromHex("#8815C9");

		Color adjusted = fg.AdjustForContrast(bg, AccessibilityLevel.AA);

		Assert.AreNotEqual("#A7E058", adjusted.ToHex());
		Assert.IsTrue(
			Color.FromHex(adjusted.ToHex()).AccessibilityLevelAgainst(bg) >= AccessibilityLevel.AA,
			$"{adjusted.ToHex()} measures {Color.FromHex(adjusted.ToHex()).ContrastRatio(bg)}:1");
	}

	[TestMethod]
	public void AdjustForContrast_KeepsALargeMoveAboveTheTargetThroughHex()
	{
		Color fg = Color.FromHex("#8D8896");
		Color bg = Color.FromHex("#E7E3F3");

		Color adjusted = fg.AdjustForContrast(bg, AccessibilityLevel.AA);
		Color written = Color.FromHex(adjusted.ToHex());

		Assert.IsTrue(written.ContrastRatio(bg) >= 4.5, $"{adjusted.ToHex()} measures {written.ContrastRatio(bg)}:1");
	}

	[TestMethod]
	[DataRow(AccessibilityLevel.AA, false, 4.5, DisplayName = "AA")]
	[DataRow(AccessibilityLevel.AA, true, 3.0, DisplayName = "AA large text")]
	[DataRow(AccessibilityLevel.AAA, false, 7.0, DisplayName = "AAA")]
	[DataRow(AccessibilityLevel.AAA, true, 4.5, DisplayName = "AAA large text")]
	public void AdjustForContrast_MeetsTheTargetAfterAHexRoundTripForRandomPairs(AccessibilityLevel level, bool largeText, double required)
	{
		Color black = Color.FromHex("#000000");
		Color white = Color.FromHex("#FFFFFF");
		uint state = 522;
		List<string> failures = [];
		int adjustedCount = 0;

		for (int i = 0; i < 3000; i++)
		{
			Color fg = Color.FromBytes(NextByte(ref state), NextByte(ref state), NextByte(ref state));
			Color bg = Color.FromBytes(NextByte(ref state), NextByte(ref state), NextByte(ref state));

			if (fg.ContrastRatio(bg) >= required
				|| (black.ContrastRatio(bg) < required && white.ContrastRatio(bg) < required))
			{
				continue;
			}

			adjustedCount++;
			Color written = Color.FromHex(fg.AdjustForContrast(bg, level, largeText).ToHex());
			double ratio = written.ContrastRatio(bg);
			if (ratio < required)
			{
				failures.Add($"{fg.ToHex()} on {bg.ToHex()} -> {written.ToHex()} ({ratio:F4}:1)");
			}
		}

		Assert.IsTrue(adjustedCount > 500, $"only {adjustedCount} pairs needed an adjustment");
		Assert.AreEqual(0, failures.Count, $"{failures.Count} of {adjustedCount} failed, e.g. {string.Join("; ", failures.GetRange(0, Math.Min(5, failures.Count)))}");
	}

	[TestMethod]
	public void AdjustForContrast_StaysWithinAByteStepOfTheSmallestMove()
	{
		// #303030 on #737373 needs one small step darker for 3:1; the quantized answer must not run further.
		Color adjusted = Color.FromHex("#303030").AdjustForContrast(Color.FromHex("#737373"), AccessibilityLevel.AA, largeText: true);
		(byte r, byte g, byte b, _) = adjusted.ToBytes();

		Assert.IsTrue(r is >= 0x29 and <= 0x2F && g is >= 0x29 and <= 0x2F && b is >= 0x29 and <= 0x2F, adjusted.ToHex());
	}

	private static byte NextByte(ref uint state)
	{
		// xorshift32: deterministic across runtimes, unlike System.Random's unseeded algorithm choices.
		state ^= state << 13;
		state ^= state >> 17;
		state ^= state << 5;
		return (byte)(state >> 24);
	}
}
