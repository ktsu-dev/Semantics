// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Quantities;

using ktsu.Semantics.Quantities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// Covers semantic overload conversions and metadata-driven relationships.
/// Issue #55.
/// </summary>
[TestClass]
public sealed class SemanticOverloadTests
{
	private const double Tolerance = 1e-10;

	// ----------------------------------------- Implicit widening to base

	[TestMethod]
	public void Weight_Widens_Implicitly_To_ForceMagnitude()
	{
		Weight<double> w = Weight<double>.FromNewton(686.0);
		ForceMagnitude<double> baseValue = w; // implicit conversion
		Assert.AreEqual(686.0, baseValue.Value, Tolerance);
	}

	[TestMethod]
	public void Distance_Widens_Implicitly_To_Length()
	{
		Distance<double> d = Distance<double>.FromMeter(42.0);
		Length<double> len = d;
		Assert.AreEqual(42.0, len.Value, Tolerance);
	}

	[TestMethod]
	public void Diameter_Widens_Implicitly_To_Length()
	{
		Diameter<double> diam = Diameter<double>.FromMeter(10.0);
		Length<double> len = diam;
		Assert.AreEqual(10.0, len.Value, Tolerance);
	}

	// ---------------------------------------- Explicit narrowing from base

	[TestMethod]
	public void ForceMagnitude_Narrows_Explicitly_To_Weight()
	{
		ForceMagnitude<double> fm = ForceMagnitude<double>.FromNewton(686.0);
		Weight<double> w = (Weight<double>)fm;
		Assert.AreEqual(686.0, w.Value, Tolerance);
	}

	[TestMethod]
	public void Length_Narrows_Explicitly_To_Distance()
	{
		Length<double> len = Length<double>.FromMeter(42.0);
		Distance<double> d = (Distance<double>)len;
		Assert.AreEqual(42.0, d.Value, Tolerance);
	}

	// --------------------------------------------- From(base) factory

	[TestMethod]
	public void Weight_From_ForceMagnitude_Constructs()
	{
		ForceMagnitude<double> fm = ForceMagnitude<double>.FromNewton(100.0);
		Weight<double> w = Weight<double>.From(fm);
		Assert.AreEqual(100.0, w.Value, Tolerance);
	}

	[TestMethod]
	public void Distance_From_Length_Constructs()
	{
		Length<double> len = Length<double>.FromMeter(7.0);
		Distance<double> d = Distance<double>.From(len);
		Assert.AreEqual(7.0, d.Value, Tolerance);
	}

	// -------------------- Round-trip widen/narrow preserves value

	[TestMethod]
	public void Weight_RoundTrip_Through_ForceMagnitude_Preserves_Value()
	{
		Weight<double> original = Weight<double>.FromNewton(123.456);
		ForceMagnitude<double> widened = original;
		Weight<double> narrowed = (Weight<double>)widened;
		Assert.AreEqual(original.Value, narrowed.Value, Tolerance);
	}

	// ------------------ Metadata-defined relationship: Diameter <-> Radius

	[TestMethod]
	public void Diameter_ToRadius_Halves_Value()
	{
		Diameter<double> d = Diameter<double>.FromMeter(10.0);
		Radius<double> r = d.ToRadius();
		Assert.AreEqual(5.0, r.Value, Tolerance);
	}

	[TestMethod]
	public void Diameter_FromRadius_Doubles_Value()
	{
		Radius<double> r = Radius<double>.FromMeter(5.0);
		Diameter<double> d = Diameter<double>.FromRadius(r);
		Assert.AreEqual(10.0, d.Value, Tolerance);
	}

	[TestMethod]
	public void Diameter_RoundTrip_Through_Radius_Preserves_Value()
	{
		Diameter<double> d = Diameter<double>.FromMeter(20.0);
		Radius<double> r = d.ToRadius();
		Diameter<double> back = Diameter<double>.FromRadius(r);
		Assert.AreEqual(d.Value, back.Value, Tolerance);
	}

	// ----------------- Circumference ↔ Radius / Diameter (#547)

	[TestMethod]
	public void Circumference_ToRadius_Divides_By_TwoPi()
	{
		Circumference<double> c = Circumference<double>.FromMeter(2.0 * Math.PI);
		Radius<double> r = c.ToRadius();
		Assert.AreEqual(1.0, r.Value, Tolerance);
	}

	[TestMethod]
	public void Circumference_ToDiameter_Divides_By_Pi()
	{
		Circumference<double> c = Circumference<double>.FromMeter(Math.PI);
		Diameter<double> d = c.ToDiameter();
		Assert.AreEqual(1.0, d.Value, Tolerance);
	}

	[TestMethod]
	public void Circumference_FromRadius_And_FromDiameter_Agree()
	{
		Circumference<double> fromRadius = Circumference<double>.FromRadius(Radius<double>.FromMeter(3.0));
		Circumference<double> fromDiameter = Circumference<double>.FromDiameter(Diameter<double>.FromMeter(6.0));
		Assert.AreEqual(6.0 * Math.PI, fromRadius.Value, Tolerance);
		Assert.AreEqual(fromRadius.Value, fromDiameter.Value, Tolerance);
	}

	[TestMethod]
	public void Circumference_Radius_Round_Trip_Double()
	{
		Radius<double> r = Radius<double>.FromMeter(1.75);
		Assert.AreEqual(r.Value, Circumference<double>.FromRadius(r).ToRadius().Value, Tolerance);
	}

	[TestMethod]
	public void Circumference_Radius_Round_Trip_Decimal_Uses_Decimal_Pi()
	{
		Radius<decimal> r = Radius<decimal>.FromMeter(1.75m);
		Circumference<decimal> c = Circumference<decimal>.FromRadius(r);
		// 2π at decimal precision, not a double literal widened to decimal.
		Assert.IsTrue(Math.Abs(c.Value - 10.995574287564276334619251841m) < 1e-25m, $"Expected 1.75 × 2π at decimal precision, got {c.Value}");
		Assert.IsTrue(Math.Abs(r.Value - c.ToRadius().Value) < 1e-25m, $"Round trip drifted to {c.ToRadius().Value}");
	}

	[TestMethod]
	public void Circumference_Widens_To_Length_And_Narrows_Explicitly()
	{
		Circumference<double> c = Circumference<double>.FromMeter(4.0);
		Length<double> length = c;
		Circumference<double> back = Circumference<double>.From(length);
		Assert.AreEqual(4.0, length.Value, Tolerance);
		Assert.AreEqual(c.Value, back.Value, Tolerance);
	}

	// ----------------- V0 overload subtraction
	// Locked in #52: V0 - V0 returns the same V0 of T.Abs(a - b).

	[TestMethod]
	public void Weight_Minus_Weight_Returns_Absolute_Weight()
	{
		Weight<double> a = Weight<double>.FromNewton(100.0);
		Weight<double> b = Weight<double>.FromNewton(150.0);
		Weight<double> diff = a - b;
		Assert.AreEqual(50.0, diff.Value, Tolerance);
	}

	// ----------------- Storage-type genericity sanity

	[TestMethod]
	public void Diameter_ToRadius_Works_With_Float_Storage()
	{
		Diameter<float> d = Diameter<float>.FromMeter(10.0f);
		Radius<float> r = d.ToRadius();
		Assert.AreEqual(5.0f, r.Value, 1e-6f);
	}

	[TestMethod]
	public void Diameter_ToRadius_Works_With_Decimal_Storage()
	{
		Diameter<decimal> d = Diameter<decimal>.FromMeter(10m);
		Radius<decimal> r = d.ToRadius();
		Assert.AreEqual(5m, r.Value);
	}
}
