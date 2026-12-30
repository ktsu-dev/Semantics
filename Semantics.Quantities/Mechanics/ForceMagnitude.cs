// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Quantities;

using System.Numerics;

public readonly partial record struct ForceMagnitude<T>
	where T : struct, INumber<T>
{
	/// <summary>
	/// The torque this force makes at the end of a lever arm it is perpendicular to.
	/// </summary>
	/// <param name="leverArm">The distance from the axis to where the force acts.</param>
	/// <returns>The torque about the axis.</returns>
	/// <remarks>
	/// A method rather than an operator, because a force times a length is already an
	/// <see cref="Energy{T}"/>: work and torque are the same product of the same two dimensions, and
	/// only a name tells them apart. With directions, use the cross product of a
	/// <see cref="Displacement3D{T}"/> and a <see cref="Force3D{T}"/>.
	/// </remarks>
	public TorqueMagnitude<T> TorqueAt(Length<T> leverArm) => TorqueMagnitude<T>.Create(Value * leverArm.Value);
}
