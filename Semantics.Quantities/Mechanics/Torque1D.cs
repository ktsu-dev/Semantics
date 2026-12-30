// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Quantities;

using System;
using System.Numerics;

public readonly partial record struct Torque1D<T>
	where T : struct, INumber<T>
{
	/// <summary>
	/// The force this torque puts out at the end of a lever arm, perpendicular to it: what a driven
	/// wheel pushes the road with.
	/// </summary>
	/// <param name="leverArm">The distance from the axis to where the force acts.</param>
	/// <returns>The force at that distance.</returns>
	/// <exception cref="DivideByZeroException"><paramref name="leverArm"/> is zero.</exception>
	/// <remarks>
	/// The inverse of <see cref="Force1D{T}.TorqueAt"/>, and a method for the same reason.
	/// </remarks>
	public Force1D<T> ForceAt(Length<T> leverArm) => T.IsZero(leverArm.Value)
		? throw new DivideByZeroException("Cannot divide by zero.")
		: Force1D<T>.Create(Value / leverArm.Value);
}
