// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Quantities;

using System;
using System.Numerics;

/// <summary>
/// How something is turned in 3D space, as a unit quaternion.
/// </summary>
/// <remarks>
/// <para>
/// It turns what is measured in a body's own axes into the axes of the world around it, and
/// <see cref="Inverse"/> goes the other way. <see cref="Rotate{TVector}"/> takes any 3D quantity and
/// answers with the same type.
/// </para>
/// <para>
/// A quaternion and its negation are the same rotation, so each is stored as the one whose first
/// component that is not zero is positive, counting from <see cref="W"/>. Two orientations that are
/// equal compare as equal, up to the rounding of the arithmetic that made them, and
/// <see langword="default"/> is <see cref="Identity"/>.
/// </para>
/// <para>
/// Turning a vector is done in <typeparamref name="T"/>. The sine and cosine that a new rotation needs
/// go through <see langword="double"/>, so a <see langword="decimal"/> or a wider type carries about 15
/// significant digits of the angle. An integer storage type cannot hold a rotation other than
/// <see cref="Identity"/> and half turns about the axes.
/// </para>
/// </remarks>
/// <typeparam name="T">The numeric component type.</typeparam>
public readonly record struct Orientation3D<T>
	where T : struct, INumber<T>
{
	// Zero stands for one in the only case where the others are all zero, which is no turn at all.
	// That is what makes the default value a rotation rather than four zeros, which are not one.
	private readonly T w;

	/// <summary>Gets the X component of the quaternion.</summary>
	public T X { get; }

	/// <summary>Gets the Y component of the quaternion.</summary>
	public T Y { get; }

	/// <summary>Gets the Z component of the quaternion.</summary>
	public T Z { get; }

	/// <summary>Gets the W component of the quaternion, which is the cosine of half the angle.</summary>
	public T W => T.IsZero(X) && T.IsZero(Y) && T.IsZero(Z) ? T.One : w;

	private Orientation3D(T x, T y, T z, T w)
	{
		T leading = T.IsZero(w) ? T.IsZero(x) ? T.IsZero(y) ? z : y : x : w;
		bool negate = leading < T.Zero;
		X = negate ? -x : x;
		Y = negate ? -y : y;
		Z = negate ? -z : z;
		bool still = T.IsZero(x) && T.IsZero(y) && T.IsZero(z);
		this.w = still ? T.Zero : negate ? -w : w;
	}

	/// <summary>Gets the orientation of something that is not turned at all.</summary>
	public static Orientation3D<T> Identity => default;

	/// <summary>
	/// Creates an orientation from the components of a quaternion, which are brought to a length of one.
	/// </summary>
	/// <param name="x">The X component.</param>
	/// <param name="y">The Y component.</param>
	/// <param name="z">The Z component.</param>
	/// <param name="w">The W component.</param>
	/// <returns>The orientation.</returns>
	/// <exception cref="DivideByZeroException">Every component is zero.</exception>
	/// <exception cref="ArgumentException">A component is infinite or not a number.</exception>
	public static Orientation3D<T> FromQuaternion(T x, T y, T z, T w)
	{
		if (!T.IsFinite(x) || !T.IsFinite(y) || !T.IsFinite(z) || !T.IsFinite(w))
		{
			throw new ArgumentException("An orientation needs components that are finite numbers.");
		}

		T length = StorageMath.Hypot(x, y, z, w);
		return T.IsZero(length)
			? throw new DivideByZeroException("A quaternion of length zero is not a rotation.")
			: new(x / length, y / length, z / length, w / length);
	}

	/// <summary>
	/// Creates the orientation of something turned about an axis, by the right-hand rule.
	/// </summary>
	/// <param name="axis">The axis to turn about.</param>
	/// <param name="angle">How far to turn.</param>
	/// <returns>The orientation.</returns>
	public static Orientation3D<T> FromAxisAngle(Direction3D<T> axis, SignedAngle<T> angle)
	{
		(double sin, double cos) = Math.SinCos(double.CreateChecked(angle.Value) / 2);
		T s = T.CreateChecked(sin);
		return FromQuaternion(axis.X * s, axis.Y * s, axis.Z * s, T.CreateChecked(cos));
	}

	/// <summary>
	/// Creates the orientation of something turned by an angular displacement: about the way it points,
	/// by its length.
	/// </summary>
	/// <param name="turn">The turn, which is what an angular velocity makes over a duration.</param>
	/// <returns>The orientation, which is <see cref="Identity"/> for no turn.</returns>
	public static Orientation3D<T> FromTurn(AngularDisplacement3D<T> turn) =>
		Direction3D<T>.TryCreate(turn.X, turn.Y, turn.Z, out Direction3D<T> axis)
			? FromAxisAngle(axis, SignedAngle<T>.FromRadian(turn.Length()))
			: Identity;

	/// <summary>
	/// The orientation after a turn that is measured in the axes of the world: how a spinning body
	/// lies a moment later.
	/// </summary>
	/// <param name="turn">The turn, such as an angular velocity times a duration.</param>
	/// <returns>The orientation after the turn.</returns>
	public Orientation3D<T> TurnedBy(AngularDisplacement3D<T> turn) => FromTurn(turn) * this;

	/// <summary>
	/// The rotation that undoes this one, which turns the axes of the world into the body's own.
	/// </summary>
	/// <returns>The inverse rotation.</returns>
	public Orientation3D<T> Inverse() => new(-X, -Y, -Z, W);

	/// <summary>
	/// Turns a 3D quantity, which keeps its type and its magnitude.
	/// </summary>
	/// <typeparam name="TVector">The quantity, such as <see cref="Force3D{T}"/> or <see cref="Position3D{T}"/>.</typeparam>
	/// <param name="vector">The quantity in the body's own axes.</param>
	/// <returns>The quantity in the axes of the world.</returns>
	public TVector Rotate<TVector>(TVector vector)
		where TVector : struct, IVector3<TVector, T>
	{
		(T x, T y, T z) = Rotated(vector.X, vector.Y, vector.Z);
		return (TVector.UnitX * x) + (TVector.UnitY * y) + (TVector.UnitZ * z);
	}

	/// <summary>
	/// Turns a direction: which way in the world the body's own axis points.
	/// </summary>
	/// <param name="direction">The direction in the body's own axes.</param>
	/// <returns>The direction in the axes of the world.</returns>
	public Direction3D<T> Rotate(Direction3D<T> direction)
	{
		(T x, T y, T z) = Rotated(direction.X, direction.Y, direction.Z);
		return Direction3D<T>.TryCreate(x, y, z, out Direction3D<T> turned) ? turned : default;
	}

	// v + 2w(q x v) + 2(q x (q x v)), which is the quaternion product written out for a vector.
	private (T X, T Y, T Z) Rotated(T x, T y, T z)
	{
		T two = T.One + T.One;
		T tx = two * ((Y * z) - (Z * y));
		T ty = two * ((Z * x) - (X * z));
		T tz = two * ((X * y) - (Y * x));
		T scalar = W;
		return (
			x + (scalar * tx) + ((Y * tz) - (Z * ty)),
			y + (scalar * ty) + ((Z * tx) - (X * tz)),
			z + (scalar * tz) + ((X * ty) - (Y * tx)));
	}

	/// <summary>
	/// Combines two rotations: the right one first, and then the left one.
	/// </summary>
	/// <param name="left">The rotation that is applied last.</param>
	/// <param name="right">The rotation that is applied first.</param>
	/// <returns>The two together, brought back to a length of one so that rounding does not build up.</returns>
	public static Orientation3D<T> operator *(Orientation3D<T> left, Orientation3D<T> right)
	{
		T lw = left.W;
		T rw = right.W;
		return FromQuaternion(
			(lw * right.X) + (left.X * rw) + (left.Y * right.Z) - (left.Z * right.Y),
			(lw * right.Y) - (left.X * right.Z) + (left.Y * rw) + (left.Z * right.X),
			(lw * right.Z) + (left.X * right.Y) - (left.Y * right.X) + (left.Z * rw),
			(lw * rw) - (left.X * right.X) - (left.Y * right.Y) - (left.Z * right.Z));
	}

	/// <summary>
	/// Combines this rotation with one that is applied first.
	/// </summary>
	/// <param name="first">The rotation that is applied first.</param>
	/// <returns>The two together.</returns>
	public Orientation3D<T> Multiply(Orientation3D<T> first) => this * first;
}
