// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Quantities;

using System;
using System.Numerics;

/// <summary>
/// Where something points in 3D space, with a length of one and no unit: the normal of a surface, the
/// axis of a wheel, the way a vehicle faces.
/// </summary>
/// <remarks>
/// <para>
/// A quantity carries its size and its direction together, and this is the second without the first. A
/// signed or unsigned quantity times a direction is the 3D form of that quantity, every 3D form
/// answers with its own from <c>Direction()</c>, and <c>Along(direction)</c> is how much of it goes that
/// way, as the signed form:
/// </para>
/// <code>
/// Force3D&lt;double&gt; lift = Force1D&lt;double&gt;.FromNewton(40) * normal;
/// Velocity1D&lt;double&gt; closing = velocity.Along(normal);
/// </code>
/// <para>
/// <c>Normalize()</c> on a quantity keeps its dimension, so a normalized velocity is still a velocity
/// of one meter per second. A direction cannot be mistaken for one.
/// </para>
/// <para>
/// Construct instances with the factory methods rather than <see langword="default"/>, which points
/// nowhere. A fractional storage type is what this is for: an integer one truncates the components, as
/// <c>Normalize()</c> does.
/// </para>
/// </remarks>
/// <typeparam name="T">The numeric component type.</typeparam>
public readonly record struct Direction3D<T>
	where T : struct, INumber<T>
{
	/// <summary>Gets the X component.</summary>
	public T X { get; }

	/// <summary>Gets the Y component.</summary>
	public T Y { get; }

	/// <summary>Gets the Z component.</summary>
	public T Z { get; }

	private Direction3D(T x, T y, T z)
	{
		X = x;
		Y = y;
		Z = z;
	}

	/// <summary>Gets the direction of the X-axis.</summary>
	public static Direction3D<T> UnitX => new(T.One, T.Zero, T.Zero);

	/// <summary>Gets the direction of the Y-axis.</summary>
	public static Direction3D<T> UnitY => new(T.Zero, T.One, T.Zero);

	/// <summary>Gets the direction of the Z-axis.</summary>
	public static Direction3D<T> UnitZ => new(T.Zero, T.Zero, T.One);

	/// <summary>
	/// Creates the direction that a set of components points in, whatever their length.
	/// </summary>
	/// <param name="x">The X component.</param>
	/// <param name="y">The Y component.</param>
	/// <param name="z">The Z component.</param>
	/// <returns>The direction, with a length of one.</returns>
	/// <exception cref="DivideByZeroException">Every component is zero, so they point nowhere.</exception>
	/// <exception cref="ArgumentException">A component is infinite or not a number.</exception>
	public static Direction3D<T> Create(T x, T y, T z)
	{
		if (!T.IsFinite(x) || !T.IsFinite(y) || !T.IsFinite(z))
		{
			throw new ArgumentException("A direction needs components that are finite numbers.");
		}

		return TryCreate(x, y, z, out Direction3D<T> direction)
			? direction
			: throw new DivideByZeroException("Components that are all zero have no direction.");
	}

	/// <summary>
	/// Creates the direction that a set of components points in, when they point anywhere.
	/// </summary>
	/// <param name="x">The X component.</param>
	/// <param name="y">The Y component.</param>
	/// <param name="z">The Z component.</param>
	/// <param name="direction">The direction, or <see langword="default"/> when there is none.</param>
	/// <returns>
	/// <see langword="false"/> when every component is zero, or one of them is infinite or not a number.
	/// </returns>
	public static bool TryCreate(T x, T y, T z, out Direction3D<T> direction)
	{
		// Scaled by the largest component first, so that neither a tiny vector nor a huge one loses
		// its direction to the range of the type.
		T largest = T.Max(T.Max(T.Abs(x), T.Abs(y)), T.Abs(z));
		if (!T.IsFinite(x) || !T.IsFinite(y) || !T.IsFinite(z) || T.IsZero(largest))
		{
			direction = default;
			return false;
		}

		x /= largest;
		y /= largest;
		z /= largest;
		T length = StorageMath.Sqrt((x * x) + (y * y) + (z * z));
		direction = new(x / length, y / length, z / length);
		return true;
	}

	/// <summary>
	/// The cosine of the angle to another direction: one when they agree, zero when they are
	/// perpendicular and minus one when they are opposite.
	/// </summary>
	/// <param name="other">The other direction.</param>
	/// <returns>The dot product of the two.</returns>
	public T Dot(Direction3D<T> other) => (X * other.X) + (Y * other.Y) + (Z * other.Z);

	/// <summary>
	/// The direction perpendicular to this one and another, by the right-hand rule.
	/// </summary>
	/// <param name="other">The other direction.</param>
	/// <param name="perpendicular">The perpendicular, or <see langword="default"/> when there is none.</param>
	/// <returns><see langword="false"/> when the two are parallel, so that every perpendicular would do. Closer
	/// than a millionth of a radian counts as parallel.</returns>
	public bool TryCross(Direction3D<T> other, out Direction3D<T> perpendicular) => TryCreateFromWhatIsLeft(
		(Y * other.Z) - (Z * other.Y),
		(Z * other.X) - (X * other.Z),
		(X * other.Y) - (Y * other.X),
		out perpendicular);

	/// <summary>
	/// The direction that is left of this one in a plane: the way a slope runs under something that
	/// faces ahead.
	/// </summary>
	/// <param name="normal">The normal of the plane.</param>
	/// <param name="projected">The direction in the plane, or <see langword="default"/> when there is none.</param>
	/// <returns><see langword="false"/> when this direction is the plane's normal, or its opposite.
	/// Closer than a millionth of a radian counts as either.</returns>
	public bool TryProjectOntoPlane(Direction3D<T> normal, out Direction3D<T> projected)
	{
		T off = Dot(normal);
		return TryCreateFromWhatIsLeft(X - (normal.X * off), Y - (normal.Y * off), Z - (normal.Z * off), out projected);
	}

	/// <summary>
	/// <see cref="TryCreate"/> for components that come out of subtracting directions, where a parallel
	/// pair leaves the rounding of the type instead of zero, and that points anywhere.
	/// </summary>
	private static bool TryCreateFromWhatIsLeft(T x, T y, T z, out Direction3D<T> direction)
	{
		T rounding = T.One / T.CreateSaturating(1_000_000);
		if (T.Max(T.Max(T.Abs(x), T.Abs(y)), T.Abs(z)) <= rounding)
		{
			direction = default;
			return false;
		}

		return TryCreate(x, y, z, out direction);
	}

	/// <summary>Turns a direction around to the opposite one.</summary>
	/// <param name="direction">The direction to turn around.</param>
	/// <returns>The opposite direction.</returns>
	public static Direction3D<T> operator -(Direction3D<T> direction) => new(-direction.X, -direction.Y, -direction.Z);

	/// <summary>Turns this direction around to the opposite one.</summary>
	/// <returns>The opposite direction.</returns>
	public Direction3D<T> Negate() => -this;
}
