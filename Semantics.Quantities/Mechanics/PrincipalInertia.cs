// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Quantities;

using System;
using System.Numerics;

/// <summary>
/// How hard a body is to turn about each of its own three axes.
/// </summary>
/// <remarks>
/// <para>
/// A <see cref="MomentOfInertia{T}"/> is about one axis. A body in space has a different one about each,
/// and along its principal axes the three are all there is to it, so everything here is in the body's
/// own axes. For a body that is turned, take the world's vector into those axes and the answer back out
/// of them with its <see cref="Orientation3D{T}"/>:
/// </para>
/// <code>
/// AngularAcceleration3D&lt;double&gt; own = orientation.Inverse().Rotate(torque) / inertia;
/// AngularAcceleration3D&lt;double&gt; world = orientation.Rotate(own);
/// </code>
/// <para>
/// The torque that keeps a body spinning about an axis that is not one of its own,
/// <c>spin × (inertia * spin)</c>, is not part of these products.
/// </para>
/// </remarks>
/// <param name="X">The moment of inertia about the X-axis.</param>
/// <param name="Y">The moment of inertia about the Y-axis.</param>
/// <param name="Z">The moment of inertia about the Z-axis.</param>
/// <typeparam name="T">The numeric storage type.</typeparam>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
	"Usage", "CA2225:Operator overloads have named alternates",
	Justification = "Physics relationship operators represent fundamental equations.")]
public readonly record struct PrincipalInertia<T>(MomentOfInertia<T> X, MomentOfInertia<T> Y, MomentOfInertia<T> Z)
	where T : struct, INumber<T>
{
	/// <summary>Multiplies an inertia by an angular velocity to produce an angular momentum.</summary>
	/// <param name="inertia">The inertia.</param>
	/// <param name="velocity">The angular velocity, in the body's own axes.</param>
	/// <returns>The angular momentum, in the body's own axes.</returns>
	public static AngularMomentum3D<T> operator *(PrincipalInertia<T> inertia, AngularVelocity3D<T> velocity) =>
		new() { X = inertia.X.Value * velocity.X, Y = inertia.Y.Value * velocity.Y, Z = inertia.Z.Value * velocity.Z };

	/// <summary>Multiplies an angular velocity by an inertia to produce an angular momentum.</summary>
	/// <param name="velocity">The angular velocity, in the body's own axes.</param>
	/// <param name="inertia">The inertia.</param>
	/// <returns>The angular momentum, in the body's own axes.</returns>
	public static AngularMomentum3D<T> operator *(AngularVelocity3D<T> velocity, PrincipalInertia<T> inertia) => inertia * velocity;

	/// <summary>Multiplies an inertia by an angular acceleration to produce a torque.</summary>
	/// <param name="inertia">The inertia.</param>
	/// <param name="acceleration">The angular acceleration, in the body's own axes.</param>
	/// <returns>The torque, in the body's own axes.</returns>
	public static Torque3D<T> operator *(PrincipalInertia<T> inertia, AngularAcceleration3D<T> acceleration) =>
		new() { X = inertia.X.Value * acceleration.X, Y = inertia.Y.Value * acceleration.Y, Z = inertia.Z.Value * acceleration.Z };

	/// <summary>Multiplies an angular acceleration by an inertia to produce a torque.</summary>
	/// <param name="acceleration">The angular acceleration, in the body's own axes.</param>
	/// <param name="inertia">The inertia.</param>
	/// <returns>The torque, in the body's own axes.</returns>
	public static Torque3D<T> operator *(AngularAcceleration3D<T> acceleration, PrincipalInertia<T> inertia) => inertia * acceleration;

	/// <summary>Divides an angular momentum by an inertia to produce an angular velocity.</summary>
	/// <param name="momentum">The angular momentum, in the body's own axes.</param>
	/// <param name="inertia">The inertia.</param>
	/// <returns>The angular velocity, in the body's own axes.</returns>
	/// <exception cref="DivideByZeroException">The inertia about one of the axes is zero.</exception>
	public static AngularVelocity3D<T> operator /(AngularMomentum3D<T> momentum, PrincipalInertia<T> inertia)
	{
		inertia.EnsureNoAxisIsZero();
		return new() { X = momentum.X / inertia.X.Value, Y = momentum.Y / inertia.Y.Value, Z = momentum.Z / inertia.Z.Value };
	}

	/// <summary>Divides a torque by an inertia to produce an angular acceleration.</summary>
	/// <param name="torque">The torque, in the body's own axes.</param>
	/// <param name="inertia">The inertia.</param>
	/// <returns>The angular acceleration, in the body's own axes.</returns>
	/// <exception cref="DivideByZeroException">The inertia about one of the axes is zero.</exception>
	public static AngularAcceleration3D<T> operator /(Torque3D<T> torque, PrincipalInertia<T> inertia)
	{
		inertia.EnsureNoAxisIsZero();
		return new() { X = torque.X / inertia.X.Value, Y = torque.Y / inertia.Y.Value, Z = torque.Z / inertia.Z.Value };
	}

	private void EnsureNoAxisIsZero()
	{
		if (T.IsZero(X.Value) || T.IsZero(Y.Value) || T.IsZero(Z.Value))
		{
			throw new DivideByZeroException("Cannot divide by an inertia that is zero about one of its axes.");
		}
	}
}
