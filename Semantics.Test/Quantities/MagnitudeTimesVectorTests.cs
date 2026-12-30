// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Quantities;

using System;
using System.IO;
using System.Linq;
using System.Text.Json;

using global::ktsu.Semantics.Quantities;
using global::ktsu.Semantics.Vocabulary;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using global::Semantics.SourceGenerators.Models;

/// <summary>
/// Issue #505: a product declared on a dimension that has only a magnitude reaches the vector and
/// signed forms of the dimension on the other side.
/// </summary>
/// <remarks>
/// <c>Mass * Acceleration -> Force</c> is declared on the mass, which has no direction, and it is
/// the acceleration that carries the components. Each of these failed to compile with CS0019
/// before, so compiling is half of what is tested.
/// </remarks>
[TestClass]
public sealed class MagnitudeTimesVectorTests
{
	private const double Tolerance = 1e-12;

	private static readonly JsonSerializerOptions ReaderOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
	};

	[TestMethod]
	public void MassTimesAcceleration3D_IsAForceInTheSameDirection()
	{
		Mass<double> mass = Mass<double>.FromKilogram(2);
		Acceleration3D<double> acceleration = Acceleration3D<double>.FromMeterPerSecondSquared(1, -2, 3);

		Force3D<double> expected = Force3D<double>.FromNewton(2, -4, 6);

		Assert.AreEqual(expected, mass * acceleration);
		Assert.AreEqual(expected, acceleration * mass);
	}

	[TestMethod]
	public void MassTimesVelocity_IsAMomentumInEveryForm()
	{
		Mass<double> mass = Mass<double>.FromKilogram(2);

		Assert.AreEqual(Momentum1D<double>.FromNewtonSecond(-6), mass * Velocity1D<double>.FromMeterPerSecond(-3));
		Assert.AreEqual(Momentum2D<double>.FromNewtonSecond(2, -4), mass * Velocity2D<double>.FromMeterPerSecond(1, -2));
		Assert.AreEqual(Momentum3D<double>.FromNewtonSecond(2, -4, 6), mass * Velocity3D<double>.FromMeterPerSecond(1, -2, 3));
		Assert.AreEqual(Momentum4D<double>.FromNewtonSecond(2, -4, 6, 8), mass * Velocity4D<double>.FromMeterPerSecond(1, -2, 3, 4));
	}

	[TestMethod]
	public void MomentumOverMass_GivesTheVelocityBack()
	{
		Mass<double> mass = Mass<double>.FromKilogram(4);
		Velocity3D<double> velocity = Velocity3D<double>.FromMeterPerSecond(1, -2, 3);

		Velocity3D<double> back = mass * velocity / mass;

		Assert.AreEqual(velocity, back);
	}

	[TestMethod]
	public void ForceOverMass_IsAnAcceleration()
	{
		Acceleration3D<double> acceleration = Force3D<double>.FromNewton(0, -9, 3) / Mass<double>.FromKilogram(3);

		Assert.AreEqual(Acceleration3D<double>.FromMeterPerSecondSquared(0, -3, 1), acceleration);
	}

	[TestMethod]
	public void DividingAVectorByAZeroMass_Throws() =>
		Assert.ThrowsExactly<DivideByZeroException>(() => Momentum3D<double>.FromNewtonSecond(1, 0, 0) / Mass<double>.Zero);

	[TestMethod]
	public void AnOverloadOfTheVector_ReachesTheProductToo()
	{
		Force3D<double> weight = Mass<double>.FromKilogram(10) * GravitationalField3D<double>.FromMeterPerSecondSquared(0, -9.8, 0);

		Assert.AreEqual(-98.0, weight.Y, 1e-9);
	}

	[TestMethod]
	public void CapacitanceTimesANegativeVoltage_IsANegativeCharge()
	{
		Charge<double> charge = Capacitance<double>.FromFarad(2) * Voltage<double>.FromVolt(-3);

		Assert.AreEqual(-6.0, charge.Value, Tolerance);
	}

	[TestMethod]
	public void MassTimesArea_IsTheInertiaOfAPointMass()
	{
		Mass<double> mass = Mass<double>.FromKilogram(3);
		Radius<double> radius = Radius<double>.FromMeter(2);

		MomentOfInertia<double> inertia = mass * (radius * radius);

		Assert.AreEqual(12.0, inertia.Value, Tolerance);
		Assert.AreEqual(3.0, (inertia / (radius * radius)).Value, Tolerance);
	}

	[TestMethod]
	public void ASpring_PushesTheWayItIsMoved()
	{
		Stiffness<double> spring = Stiffness<double>.FromNewtonPerMeter(200);

		Assert.AreEqual(Force1D<double>.FromNewton(-10), spring * Displacement1D<double>.FromMeter(-0.05));
		Assert.AreEqual(Force3D<double>.FromNewton(0, 20, 0), spring * Displacement3D<double>.FromMeter(0, 0.1, 0));
	}

	[TestMethod]
	public void ForceOverLength_NarrowsToAStiffness()
	{
		Stiffness<double> spring = Stiffness<double>.From(ForceMagnitude<double>.FromNewton(50) / Length<double>.FromMeter(0.25));

		Assert.AreEqual(200.0, spring.Value, Tolerance);
	}

	[TestMethod]
	public void ADamper_PushesInProportionToTheSpeed()
	{
		DampingCoefficient<double> damper = DampingCoefficient<double>.FromNewtonSecondPerMeter(30);

		Assert.AreEqual(Force1D<double>.FromNewton(-60), damper * Velocity1D<double>.FromMeterPerSecond(-2));
		Assert.AreEqual(Force3D<double>.FromNewton(30, 0, -60), damper * Velocity3D<double>.FromMeterPerSecond(1, 0, -2));
		Assert.AreEqual(damper, ForceMagnitude<double>.FromNewton(60) / Speed<double>.FromMeterPerSecond(2));
	}

	[TestMethod]
	public void StiffnessAndDamping_CannotBeNegative()
	{
		_ = Assert.ThrowsExactly<ArgumentException>(() => Stiffness<double>.FromNewtonPerMeter(-1));
		_ = Assert.ThrowsExactly<ArgumentException>(() => DampingCoefficient<double>.FromNewtonSecondPerMeter(-1));
	}

	/// <summary>
	/// No product declared without explicit forms drops one that the other operand and the result
	/// both have, whichever of the two operands carries it.
	/// </summary>
	/// <remarks>
	/// Over the production metadata, so a relationship added later is held to it as well.
	/// </remarks>
	[TestMethod]
	public void NoProductDropsAFormTheOtherOperandAndTheResultShare()
	{
		string json = File.ReadAllText(Path.Join(AppContext.BaseDirectory, "GeneratorMetadata", "dimensions.json"));
		DimensionsMetadata metadata = JsonSerializer.Deserialize<DimensionsMetadata>(json, ReaderOptions)
			?? throw new InvalidOperationException("dimensions.json is empty.");

		DimensionDeclaration[] dimensions = [.. metadata.ToDeclarations()];
		QuantityVocabulary vocabulary = QuantityVocabulary.FromDimensions(dimensions);
		string[] refused = [.. vocabulary.Refused.Select(issue => issue.Subject)];

		string[] dropped =
		[
			.. from dimension in dimensions
			   from product in dimension.Integrals
			   where product.Forms.Count == 0 && !refused.Contains($"{dimension.Name} * {product.Other} -> {product.Result}")
			   from form in Enumerable.Range(1, DimensionDeclaration.FormCount - 1)
			   let carrier = dimensions.Single(other => other.Name == product.Other).Form(form)
			   let result = dimensions.Single(other => other.Name == product.Result).Form(form)
			   where carrier is not null && result is not null
			   let magnitude = dimension.Form(0)!.Base
			   where !vocabulary.Relationships.Any(emitted =>
				   emitted.Kind == RelationshipKind.Product
					   && emitted.Left == magnitude
					   && emitted.Right == carrier.Base
					   && emitted.Result == result.Base)
			   select $"{magnitude} * {carrier.Base} -> {result.Base}",
		];

		Assert.IsEmpty(dropped, $"products missing a form: {string.Join(", ", dropped)}");
	}
}
