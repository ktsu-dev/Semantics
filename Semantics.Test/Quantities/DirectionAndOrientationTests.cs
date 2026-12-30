// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Test.Quantities;

using System;
using System.Numerics;

using ktsu.Semantics.Quantities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// A direction without a unit, a rotation, and an inertia about three axes.
/// </summary>
[TestClass]
public sealed class DirectionAndOrientationTests
{
	private const double Tolerance = 1e-12;

	private static readonly Orientation3D<double> QuarterTurnAboutZ =
		Orientation3D<double>.FromAxisAngle(Direction3D<double>.UnitZ, SignedAngle<double>.FromDegree(90));

	private static void AreClose(double x, double y, double z, double actualX, double actualY, double actualZ)
	{
		Assert.AreEqual(x, actualX, Tolerance);
		Assert.AreEqual(y, actualY, Tolerance);
		Assert.AreEqual(z, actualZ, Tolerance);
	}

	private static void AreClose(double x, double y, double z, Direction3D<double> actual) =>
		AreClose(x, y, z, actual.X, actual.Y, actual.Z);

	// ------------------------------------------------------------ Directions

	[TestMethod]
	public void ADirection_HasALengthOfOneWhateverItWasMadeFrom()
	{
		AreClose(0.6, 0, -0.8, Direction3D<double>.Create(3, 0, -4));
		AreClose(0.6, 0, -0.8, Direction3D<double>.Create(3e-200, 0, -4e-200));
		AreClose(0.6, 0, -0.8, Direction3D<double>.Create(3e200, 0, -4e200));
	}

	[TestMethod]
	public void SomethingThatPointsNowhere_HasNoDirection()
	{
		_ = Assert.ThrowsExactly<DivideByZeroException>(() => Direction3D<double>.Create(0, 0, 0));
		_ = Assert.ThrowsExactly<DivideByZeroException>(() => Velocity3D<double>.Zero.Direction());
		Assert.IsFalse(Direction3D<double>.TryCreate(0, 0, 0, out _));
	}

	[TestMethod]
	[DataRow(double.NaN)]
	[DataRow(double.PositiveInfinity)]
	public void AComponentThatIsNotAFiniteNumber_IsRefused(double component)
	{
		_ = Assert.ThrowsExactly<ArgumentException>(() => Direction3D<double>.Create(1, component, 0));
		Assert.IsFalse(Direction3D<double>.TryCreate(1, component, 0, out _));
	}

	[TestMethod]
	public void MagnitudeTimesDirection_PutsAVectorBackTogether()
	{
		Force3D<double> force = Force3D<double>.FromNewton(3, -4, 12);

		Force3D<double> back = force.Magnitude() * force.Direction();

		AreClose(3, -4, 12, back.X, back.Y, back.Z);
	}

	[TestMethod]
	public void ASignedQuantity_PointsTheOtherWayWhenItIsNegative()
	{
		Assert.AreEqual(
			Force3D<double>.FromNewton(0, -40, 0),
			Force1D<double>.FromNewton(-40) * Direction3D<double>.UnitY);
		Assert.AreEqual(
			AngularVelocity3D<double>.FromRadianPerSecond(-7, 0, 0),
			Direction3D<double>.UnitX * AngularVelocity1D<double>.FromRadianPerSecond(-7));
	}

	[TestMethod]
	public void AnOverload_TakesADirectionToo() =>
		Assert.AreEqual(
			Force3D<double>.FromNewton(0, -700, 0),
			Weight<double>.FromNewton(700) * -Direction3D<double>.UnitY);

	[TestMethod]
	public void Along_IsHowMuchGoesThatWayWithItsSign()
	{
		Velocity3D<double> velocity = Velocity3D<double>.FromMeterPerSecond(3, -4, 0);

		Assert.AreEqual(Velocity1D<double>.FromMeterPerSecond(-4), velocity.Along(Direction3D<double>.UnitY));
		Assert.AreEqual(Velocity1D<double>.FromMeterPerSecond(4), velocity.Along(-Direction3D<double>.UnitY));
		Assert.AreEqual(Displacement1D<double>.FromMeter(2), Position3D<double>.FromMeter(5, 2, 9).Along(Direction3D<double>.UnitY));
	}

	[TestMethod]
	public void Cross_FollowsTheRightHand()
	{
		Assert.IsTrue(Direction3D<double>.UnitX.TryCross(Direction3D<double>.Create(1, 1, 0), out Direction3D<double> perpendicular));
		Assert.AreEqual(Direction3D<double>.UnitZ, perpendicular);

		Assert.IsFalse(Direction3D<double>.UnitX.TryCross(-Direction3D<double>.UnitX, out _));
	}

	[TestMethod]
	public void ProjectingOntoASlope_RunsAlongIt()
	{
		Direction3D<double> slope = Direction3D<double>.Create(0, 1, -1);

		Assert.IsTrue(Direction3D<double>.UnitZ.TryProjectOntoPlane(slope, out Direction3D<double> uphill));
		AreClose(0, Math.Sqrt(0.5), Math.Sqrt(0.5), uphill);
		Assert.AreEqual(0, uphill.Dot(slope), Tolerance);

		Assert.IsFalse(Direction3D<double>.UnitZ.TryProjectOntoPlane(Direction3D<double>.UnitZ, out _));
	}

	[TestMethod]
	[DataRow(0f, 1f, -1f)]
	[DataRow(1f, 2f, 3f)]
	[DataRow(-0.3f, 0.7f, 0.1f)]
	[DataRow(5f, -1f, 11f)]
	public void WhatRoundingLeavesOfAParallelPair_IsNotADirection(float x, float y, float z)
	{
		Direction3D<float> single = Direction3D<float>.Create(x, y, z);
		Direction3D<float> remade = Direction3D<float>.Create(single.X * 3, single.Y * 3, single.Z * 3);
		Direction3D<double> twice = Direction3D<double>.Create(x, y, z);

		Assert.IsFalse(single.TryProjectOntoPlane(single, out _));
		Assert.IsFalse(single.TryProjectOntoPlane(-remade, out _));
		Assert.IsFalse(single.TryCross(remade, out _));
		Assert.IsFalse(twice.TryProjectOntoPlane(-twice, out _));
	}

	[TestMethod]
	public void ASmallAngleBetweenTwoDirections_StillHasAPerpendicular()
	{
		Direction3D<double> nearlyX = Direction3D<double>.Create(1, 1e-5, 0);

		Assert.IsTrue(Direction3D<double>.UnitX.TryCross(nearlyX, out Direction3D<double> perpendicular));
		AreClose(0, 0, 1, perpendicular);
		Assert.IsTrue(nearlyX.TryProjectOntoPlane(Direction3D<double>.UnitX, out Direction3D<double> aside));
		AreClose(0, 1, 0, aside);
	}

	// ----------------------------------------------------------- Orientations

	[TestMethod]
	public void AQuarterTurnAboutZ_TakesXToY()
	{
		AreClose(0, 1, 0, QuarterTurnAboutZ.Rotate(Direction3D<double>.UnitX));
		AreClose(-1, 0, 0, QuarterTurnAboutZ.Rotate(Direction3D<double>.UnitY));
	}

	[TestMethod]
	public void Rotate_KeepsTheTypeOfTheQuantity()
	{
		Force3D<double> force = QuarterTurnAboutZ.Rotate(Force3D<double>.FromNewton(10, 0, 5));
		Position3D<double> position = QuarterTurnAboutZ.Rotate(Position3D<double>.FromMeter(0, 2, 0));

		AreClose(0, 10, 5, force.X, force.Y, force.Z);
		AreClose(-2, 0, 0, position.X, position.Y, position.Z);
	}

	/// <summary>
	/// The components and the order of a product mean what they do in <see cref="Quaternion"/>, so an
	/// orientation can be taken from one or given to one as it is.
	/// </summary>
	[TestMethod]
	public void AgreesWithSystemNumerics()
	{
		Quaternion first = Quaternion.CreateFromYawPitchRoll(0.7f, 0.4f, -1.1f);
		Quaternion second = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(1, -2, 3)), 2.5f);
		Orientation3D<float> together =
			Orientation3D<float>.FromQuaternion(second.X, second.Y, second.Z, second.W)
			* Orientation3D<float>.FromQuaternion(first.X, first.Y, first.Z, first.W);

		Vector3 expected = Vector3.Transform(new(1, 2, -3), second * first);
		Displacement3D<float> actual = together.Rotate(Displacement3D<float>.FromMeter(1, 2, -3));

		Assert.AreEqual(expected.X, actual.X, 1e-5f);
		Assert.AreEqual(expected.Y, actual.Y, 1e-5f);
		Assert.AreEqual(expected.Z, actual.Z, 1e-5f);
	}

	[TestMethod]
	public void TheInverse_UndoesATurn()
	{
		Orientation3D<double> turned = Orientation3D<double>.FromQuaternion(1, -2, 3, 0.5);
		Velocity3D<double> velocity = Velocity3D<double>.FromMeterPerSecond(4, 5, 6);

		Velocity3D<double> back = turned.Inverse().Rotate(turned.Rotate(velocity));

		AreClose(4, 5, 6, back.X, back.Y, back.Z);
	}

	[TestMethod]
	public void SpinningForAWhile_TurnsAboutTheWorldsAxis()
	{
		AngularVelocity3D<double> spin = AngularVelocity3D<double>.FromRadianPerSecond(0, Math.PI, 0);

		Orientation3D<double> after = QuarterTurnAboutZ.TurnedBy(spin * Duration<double>.FromSecond(0.5));

		// The body's own X points along the world's Y, which a turn about Y leaves alone.
		AreClose(0, 1, 0, after.Rotate(Direction3D<double>.UnitX));
		AreClose(0, 0, 1, after.Rotate(Direction3D<double>.UnitY));
	}

	[TestMethod]
	public void NoSpin_LeavesAnOrientationAsItWas()
	{
		Assert.AreEqual(QuarterTurnAboutZ, QuarterTurnAboutZ.TurnedBy(AngularDisplacement3D<double>.Zero));
		Assert.AreEqual(Orientation3D<double>.Identity, Orientation3D<double>.FromTurn(AngularDisplacement3D<double>.Zero));
	}

	[TestMethod]
	public void TheDefaultOrientation_IsNoTurnRatherThanAnInvalidOne()
	{
		Orientation3D<double> still = default;

		Assert.AreEqual(1.0, still.W);
		Assert.AreEqual(Orientation3D<double>.FromQuaternion(0, 0, 0, -3), still);
		Assert.AreEqual(Force3D<double>.FromNewton(1, 2, 3), still.Rotate(Force3D<double>.FromNewton(1, 2, 3)));
		Assert.AreEqual(QuarterTurnAboutZ, still * QuarterTurnAboutZ);
	}

	[TestMethod]
	public void AQuaternionAndItsNegation_AreTheSameOrientation()
	{
		Assert.AreEqual(
			Orientation3D<double>.FromQuaternion(1, 2, 3, 4),
			Orientation3D<double>.FromQuaternion(-1, -2, -3, -4));
		Assert.AreEqual(
			Orientation3D<double>.FromQuaternion(0, 1, 0, 0),
			Orientation3D<double>.FromQuaternion(0, -1, 0, 0));
	}

	[TestMethod]
	public void AQuaternionThatIsNotARotation_IsRefused()
	{
		_ = Assert.ThrowsExactly<DivideByZeroException>(() => Orientation3D<double>.FromQuaternion(0, 0, 0, 0));
		_ = Assert.ThrowsExactly<ArgumentException>(() => Orientation3D<double>.FromQuaternion(double.NaN, 0, 0, 1));
	}

	/// <summary>
	/// Many small turns do not wear the length away, which is what makes a rotation shrink or shear.
	/// </summary>
	[TestMethod]
	public void ManySmallTurns_StayARotation()
	{
		Orientation3D<float> orientation = Orientation3D<float>.Identity;
		AngularDisplacement3D<float> step = AngularDisplacement3D<float>.FromRadian(0.01f, 0.02f, -0.015f);

		for (int i = 0; i < 100_000; i++)
		{
			orientation = orientation.TurnedBy(step);
		}

		Assert.AreEqual(1f, orientation.Rotate(Displacement3D<float>.UnitX).Length(), 1e-5f);
	}

	[TestMethod]
	public void ADecimal_TurnsToo()
	{
		Orientation3D<decimal> half = Orientation3D<decimal>.FromAxisAngle(Direction3D<decimal>.UnitZ, SignedAngle<decimal>.FromDegree(180));

		Displacement3D<decimal> turned = half.Rotate(Displacement3D<decimal>.FromMeter(2, 3, 4));

		Assert.AreEqual(-2m, turned.X, 1e-12m);
		Assert.AreEqual(-3m, turned.Y, 1e-12m);
		Assert.AreEqual(4m, turned.Z, 1e-12m);
	}

	// -------------------------------------------------- Inertia on three axes

	private static readonly PrincipalInertia<double> Inertia = new(
		MomentOfInertia<double>.FromKilogramMeterSquared(2),
		MomentOfInertia<double>.FromKilogramMeterSquared(4),
		MomentOfInertia<double>.FromKilogramMeterSquared(8));

	[TestMethod]
	public void InertiaOnThreeAxes_WeighsEachOnItsOwn()
	{
		AngularVelocity3D<double> spin = AngularVelocity3D<double>.FromRadianPerSecond(1, -1, 0.5);

		AngularMomentum3D<double> momentum = Inertia * spin;

		Assert.AreEqual(AngularMomentum3D<double>.FromKilogramMeterSquaredPerSecond(2, -4, 4), momentum);
		Assert.AreEqual(spin, momentum / Inertia);
	}

	[TestMethod]
	public void TorqueOverInertiaOnThreeAxes_IsAnAngularAcceleration()
	{
		AngularAcceleration3D<double> acceleration = Torque3D<double>.FromNewtonMeter(8, 8, 8) / Inertia;

		Assert.AreEqual(AngularAcceleration3D<double>.FromRadianPerSecondSquared(4, 2, 1), acceleration);
		Assert.AreEqual(Torque3D<double>.FromNewtonMeter(8, 8, 8), Inertia * acceleration);
	}

	[TestMethod]
	public void ABodyThatIsTurned_IsAsHardToTurnAsItsOwnAxisSays()
	{
		// Its own Y points along the world's -X, so a torque about X meets the inertia about Y.
		Torque3D<double> torque = Torque3D<double>.FromNewtonMeter(8, 0, 0);

		AngularAcceleration3D<double> acceleration =
			QuarterTurnAboutZ.Rotate(QuarterTurnAboutZ.Inverse().Rotate(torque) / Inertia);

		AreClose(2, 0, 0, acceleration.X, acceleration.Y, acceleration.Z);
	}

	[TestMethod]
	public void DividingByAnInertiaThatIsZeroOnAnAxis_Throws()
	{
		PrincipalInertia<double> rod = Inertia with { Z = MomentOfInertia<double>.Zero };

		_ = Assert.ThrowsExactly<DivideByZeroException>(() => Torque3D<double>.FromNewtonMeter(1, 0, 0) / rod);
		_ = Assert.ThrowsExactly<DivideByZeroException>(() => AngularMomentum3D<double>.FromKilogramMeterSquaredPerSecond(1, 0, 0) / rod);
	}
}
