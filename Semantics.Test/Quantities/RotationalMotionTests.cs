// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Quantities;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

using global::ktsu.Semantics.Quantities;
using global::ktsu.Semantics.Vocabulary;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using global::Semantics.SourceGenerators.Models;

/// <summary>
/// The rotational relationships, which declare <c>dropsAngle</c>: the radian in them goes nowhere,
/// and the other seven axes are checked as they are for everything else.
/// </summary>
[TestClass]
public sealed class RotationalMotionTests
{
	private const double Tolerance = 1e-12;

	private static readonly JsonSerializerOptions ReaderOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
	};

	private static readonly MomentOfInertia<double> Inertia = MomentOfInertia<double>.FromKilogramMeterSquared(3);

	[TestMethod]
	public void TorqueOverInertia_IsAnAngularAcceleration()
	{
		Assert.AreEqual(
			AngularAcceleration1D<double>.FromRadianPerSecondSquared(-4),
			Torque1D<double>.FromNewtonMeter(-12) / Inertia);
		Assert.AreEqual(
			AngularAcceleration3D<double>.FromRadianPerSecondSquared(1, -2, 0),
			Torque3D<double>.FromNewtonMeter(3, -6, 0) / Inertia);
	}

	[TestMethod]
	public void InertiaTimesAngularAcceleration_IsATorque() =>
		Assert.AreEqual(
			Torque1D<double>.FromNewtonMeter(-12),
			Inertia * AngularAcceleration1D<double>.FromRadianPerSecondSquared(-4));

	[TestMethod]
	public void InertiaTimesSpin_IsAnAngularMomentumAndComesBack()
	{
		AngularVelocity1D<double> spin = AngularVelocity1D<double>.FromRadianPerSecond(-5);

		AngularMomentum1D<double> momentum = Inertia * spin;

		Assert.AreEqual(AngularMomentum1D<double>.FromKilogramMeterSquaredPerSecond(-15), momentum);
		Assert.AreEqual(spin, momentum / Inertia);
	}

	[TestMethod]
	public void DividingATorqueByNoInertia_Throws() =>
		Assert.ThrowsExactly<DivideByZeroException>(() => Torque1D<double>.FromNewtonMeter(1) / MomentOfInertia<double>.Zero);

	[TestMethod]
	public void TorqueThroughAnAngle_IsWorkInRadiansWhateverTheUnit()
	{
		Energy<double> work = TorqueMagnitude<double>.FromNewtonMeter(10) * Angle<double>.FromDegree(180);

		Assert.AreEqual(10 * Math.PI, work.Value, Tolerance);
	}

	[TestMethod]
	public void TorqueTimesAngularSpeed_IsPower()
	{
		TorqueMagnitude<double> torque = TorqueMagnitude<double>.FromNewtonMeter(200);
		AngularSpeed<double> speed = AngularSpeed<double>.FromRevolutionPerMinute(3000);

		Power<double> power = torque * speed;

		Assert.AreEqual(200 * 100 * Math.PI, power.Value, 1e-9);
		Assert.AreEqual(torque.Value, (power / speed).Value, 1e-9);
	}

	[TestMethod]
	public void SpinTimesRadius_IsTheRimVelocityAndComesBack()
	{
		AngularVelocity1D<double> spin = AngularVelocity1D<double>.FromRadianPerSecond(-20);
		Radius<double> radius = Radius<double>.FromMeter(0.25);

		Velocity1D<double> rim = spin * radius;

		Assert.AreEqual(Velocity1D<double>.FromMeterPerSecond(-5), rim);
		Assert.AreEqual(spin, rim / radius);
	}

	/// <summary>
	/// A length over a speed keeps the meaning it had: the unsigned division is still a frequency.
	/// </summary>
	[TestMethod]
	public void SpeedOverLength_IsStillAFrequency()
	{
		Frequency<double> frequency = Speed<double>.FromMeterPerSecond(340) / Wavelength<double>.FromMeter(0.5);

		Assert.AreEqual(680.0, frequency.Value, Tolerance);
	}

	/// <summary>
	/// ω × r, in that order. No exponent can tell it from its negation, so the sign is what is pinned.
	/// </summary>
	[TestMethod]
	public void SpinCrossedWithAnArm_IsTheVelocityAtItsEnd()
	{
		AngularVelocity3D<double> aboutZ = AngularVelocity3D<double>.FromRadianPerSecond(0, 0, 2);

		Assert.AreEqual(
			Velocity3D<double>.FromMeterPerSecond(0, 6, 0),
			aboutZ.Cross(Displacement3D<double>.FromMeter(3, 0, 0)));
		Assert.AreEqual(
			Velocity3D<double>.FromMeterPerSecond(-6, 0, 0),
			aboutZ.Cross(Position3D<double>.FromMeter(0, 3, 0)));
	}

	[TestMethod]
	public void AForceAtALeverArm_MakesATorqueThatGivesTheForceBack()
	{
		Force1D<double> force = Force1D<double>.FromNewton(-80);
		Radius<double> arm = Radius<double>.FromMeter(0.5);

		Torque1D<double> torque = force.TorqueAt(arm);

		Assert.AreEqual(Torque1D<double>.FromNewtonMeter(-40), torque);
		Assert.AreEqual(force, torque.ForceAt(arm));
		Assert.AreEqual(40.0, force.Magnitude().TorqueAt(arm).Value, Tolerance);
		Assert.AreEqual(80.0, torque.Magnitude().ForceAt(arm).Value, Tolerance);
	}

	[TestMethod]
	public void ATorqueAtNoLeverArm_Throws()
	{
		_ = Assert.ThrowsExactly<DivideByZeroException>(() => Torque1D<double>.FromNewtonMeter(1).ForceAt(Length<double>.Zero));
		_ = Assert.ThrowsExactly<DivideByZeroException>(() => TorqueMagnitude<double>.FromNewtonMeter(1).ForceAt(Length<double>.Zero));
	}

	/// <summary>
	/// Every relationship that leaves the angle out needs to. One that is true on all eight axes has
	/// no exception to ask for, and asking anyway would hide the next mistake in it.
	/// </summary>
	[TestMethod]
	public void OnlyRelationshipsThatNeedItDropTheAngle()
	{
		string json = File.ReadAllText(Path.Join(AppContext.BaseDirectory, "GeneratorMetadata", "dimensions.json"));
		DimensionsMetadata metadata = JsonSerializer.Deserialize<DimensionsMetadata>(json, ReaderOptions)
			?? throw new InvalidOperationException("dimensions.json is empty.");

		RelationshipDefinition[] dropping =
		[
			.. metadata.PhysicalDimensions
				.SelectMany(dimension => dimension.Integrals.Concat(dimension.Derivatives).Concat(dimension.DotProducts).Concat(dimension.CrossProducts))
				.Where(relationship => relationship.DropsAngle),
		];

		foreach (RelationshipDefinition relationship in dropping)
		{
			relationship.DropsAngle = false;
		}

		string[] refused =
		[
			.. QuantityVocabulary.FromDimensions(metadata.ToDeclarations()).Refused
				.Where(issue => issue.Kind == VocabularyIssueKind.NotDimensionallyTrue)
				.Select(issue => issue.Subject)
				.OrderBy(subject => subject, StringComparer.Ordinal),
		];

		string[] expected =
		[
			"AngularVelocity * Length -> Velocity",
			"MomentOfInertia * AngularAcceleration -> Torque",
			"MomentOfInertia * AngularVelocity -> AngularMomentum",
			"Torque * AngularDisplacement -> Energy",
			"Torque * AngularVelocity -> Power",
			"cross(AngularVelocity, Length) -> Velocity",
		];

		Assert.AreSequenceEqual(expected, refused);
		Assert.HasCount(expected.Length, dropping);
	}

	/// <summary>
	/// Leaving the angle out is an exception for the radian and not for the check.
	/// </summary>
	/// <param name="resultMass">The mass exponent the result declares.</param>
	/// <param name="dropsAngle">Whether the relationship asks for the exception.</param>
	/// <param name="kept">Whether it should be emitted.</param>
	[TestMethod]
	[DataRow(1, true, true)]
	[DataRow(1, false, false)]
	[DataRow(2, true, false)]
	public void DroppingTheAngle_StillChecksEveryOtherAxis(int resultMass, bool dropsAngle, bool kept)
	{
		QuantityVocabulary vocabulary = QuantityVocabulary.FromDimensions(
		[
			Dimension("Inertia", new() { ["mass"] = 1, ["length"] = 2 }, new RelationshipDeclaration("Spin", "Momentum", [], dropsAngle)),
			Dimension("Spin", new() { ["angle"] = 1, ["time"] = -1 }),
			Dimension("Momentum", new() { ["mass"] = resultMass, ["length"] = 2, ["time"] = -1 }),
		]);

		Assert.AreEqual(kept ? 1 : 0, vocabulary.Relationships.Count);
		Assert.AreEqual(kept ? 0 : 1, vocabulary.Refused.Count);
	}

	private static DimensionDeclaration Dimension(string name, Dictionary<string, int> formula, params RelationshipDeclaration[] integrals) =>
		new(name, formula, [new FormDeclaration(name, [])], integrals, [], [], []);
}
