// Copyright (c) 2023-2026 ktsu-dev contributors

namespace Semantics.SourceGenerators.Models;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Root metadata structure for physical dimensions.
/// </summary>
public class DimensionsMetadata
{
	public List<PhysicalDimension> PhysicalDimensions { get; set; } = [];

	/// <summary>
	/// Validates the deserialised metadata, returning a list of human-readable issues.
	/// An empty list means the metadata is well-formed.
	/// </summary>
	/// <remarks>
	/// Per #60: catches malformed entries before they reach the generator emit
	/// pass, so problems surface as Roslyn diagnostics rather than a mid-emit crash
	/// or a silently dropped operator. Cross-dimension reference checks are still
	/// performed in the generator (#56 / SEM001) because they need the full
	/// dimension map.
	/// </remarks>
	public List<string> Validate()
	{
		List<string> issues = [];

		if (PhysicalDimensions.Count == 0)
		{
			issues.Add("dimensions.json contains no physicalDimensions entries.");
			return issues;
		}

		HashSet<string> seenDimensionNames = [];
		HashSet<string> seenTypeNames = [];

		foreach (PhysicalDimension dim in PhysicalDimensions)
		{
			ValidateDimension(dim, seenDimensionNames, seenTypeNames, issues);
		}

		return issues;
	}

	/// <summary>
	/// Validates a single dimension entry. <paramref name="seenDimensionNames"/> and
	/// <paramref name="seenTypeNames"/> accumulate across the whole document so duplicates
	/// are detected across dimensions, not just within one.
	/// </summary>
	private static void ValidateDimension(
		PhysicalDimension dim,
		HashSet<string> seenDimensionNames,
		HashSet<string> seenTypeNames,
		List<string> issues)
	{
		string label = string.IsNullOrEmpty(dim.Name) ? "<unnamed>" : dim.Name;

		if (string.IsNullOrEmpty(dim.Name))
		{
			issues.Add("A physicalDimensions entry is missing 'name'.");
		}
		else if (!seenDimensionNames.Add(dim.Name))
		{
			issues.Add($"Dimension '{dim.Name}' is declared more than once.");
		}

		if (string.IsNullOrEmpty(dim.Symbol))
		{
			issues.Add($"Dimension '{label}' is missing 'symbol'.");
		}

		ValidateAvailableUnits(dim, label, issues);
		ValidateVectorForms(dim, label, seenTypeNames, issues);
	}

	private static void ValidateAvailableUnits(PhysicalDimension dim, string label, List<string> issues)
	{
		if (dim.AvailableUnits.Count == 0)
		{
			issues.Add($"Dimension '{label}' has an empty 'availableUnits' list.");
			return;
		}

		foreach (string unit in dim.AvailableUnits.Where(string.IsNullOrWhiteSpace))
		{
			issues.Add($"Dimension '{label}' has a blank entry in 'availableUnits'.");
		}
	}

	private static void ValidateVectorForms(PhysicalDimension dim, string label, HashSet<string> seenTypeNames, List<string> issues)
	{
		VectorFormDefinition?[] forms = [
			dim.Quantities.Vector0,
			dim.Quantities.Vector1,
			dim.Quantities.Vector2,
			dim.Quantities.Vector3,
			dim.Quantities.Vector4,
		];

		if (System.Array.TrueForAll(forms, f => f == null))
		{
			issues.Add($"Dimension '{label}' declares no vector forms (vector0..vector4).");
		}

		for (int i = 0; i < forms.Length; i++)
		{
			VectorFormDefinition? form = forms[i];
			if (form == null)
			{
				continue;
			}

			ValidateVectorForm(form, label, i, seenTypeNames, issues);
		}
	}

	/// <summary>
	/// Validates one declared vector form: its <c>base</c> type name plus every overload name,
	/// all of which share the one <paramref name="seenTypeNames"/> namespace.
	/// </summary>
	private static void ValidateVectorForm(
		VectorFormDefinition form,
		string label,
		int formIndex,
		HashSet<string> seenTypeNames,
		List<string> issues)
	{
		if (string.IsNullOrEmpty(form.Base))
		{
			issues.Add($"Dimension '{label}' vector{formIndex} is missing 'base'.");
		}
		else if (!seenTypeNames.Add(form.Base))
		{
			issues.Add($"Type name '{form.Base}' (dimension '{label}' vector{formIndex}) collides with another base or overload.");
		}

		// Only the name is inspected, so iterate the names directly.
		foreach (string overloadName in form.Overloads.Select(overload => overload.Name))
		{
			if (string.IsNullOrEmpty(overloadName))
			{
				issues.Add($"Dimension '{label}' vector{formIndex} has an overload missing 'name'.");
				continue;
			}

			if (!seenTypeNames.Add(overloadName))
			{
				issues.Add($"Overload type name '{overloadName}' (dimension '{label}' vector{formIndex}) collides with another base or overload.");
			}
		}
	}
}

/// <summary>
/// Definition of a physical dimension with vector form quantities and relationships.
/// Relationships reference dimension names and are resolved to concrete types at each vector form.
/// </summary>
public class PhysicalDimension
{
	public string Name { get; set; } = string.Empty;
	public string Symbol { get; set; } = string.Empty;
	public Dictionary<string, int> DimensionalFormula { get; set; } = [];
	public List<string> AvailableUnits { get; set; } = [];
	public VectorFormsMap Quantities { get; set; } = new();
	public List<RelationshipDefinition> Integrals { get; set; } = [];
	public List<RelationshipDefinition> Derivatives { get; set; } = [];
	public List<RelationshipDefinition> DotProducts { get; set; } = [];
	public List<RelationshipDefinition> CrossProducts { get; set; } = [];
}

/// <summary>
/// Map of vector forms for a physical dimension.
/// Each entry is nullable; absent entries mean that vector form is not available.
/// </summary>
public class VectorFormsMap
{
	public VectorFormDefinition? Vector0 { get; set; }
	public VectorFormDefinition? Vector1 { get; set; }
	public VectorFormDefinition? Vector2 { get; set; }
	public VectorFormDefinition? Vector3 { get; set; }
	public VectorFormDefinition? Vector4 { get; set; }
}

/// <summary>
/// Definition of a single vector form within a dimension.
/// </summary>
public class VectorFormDefinition
{
	/// <summary>Gets or sets the base type name for this vector form.</summary>
	public string Base { get; set; } = string.Empty;

	/// <summary>Gets or sets optional semantic overloads for this vector form.</summary>
	public List<OverloadDefinition> Overloads { get; set; } = [];
}

/// <summary>
/// Definition of a semantic overload (typed alias) for a base quantity type.
/// </summary>
public class OverloadDefinition
{
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;
	public Dictionary<string, string> Relationships { get; set; } = [];

	/// <summary>
	/// Optional per-overload physical constraints. Currently only <c>minExclusive</c> is
	/// honoured (per #51): when set on a V0 overload, the generated <c>From{Unit}</c>
	/// factories use <c>Vector0Guards.EnsurePositive</c> instead of the default
	/// <c>EnsureNonNegative</c>, so a strict-positive overload like <c>Wavelength</c>
	/// rejects a zero input. The field is a string so it can hold a literal SI-base-unit
	/// value (e.g. <c>"0"</c>); the generator emits <c>T.CreateChecked(...)</c> around it.
	/// </summary>
	public PhysicalConstraints? PhysicalConstraints { get; set; }
}

/// <summary>
/// Per-overload physical constraints applied at construction time, on top of the structural
/// V0 non-negativity invariant. Only <c>MinExclusive</c> is implemented today; the other
/// fields are reserved for future per-overload bounds (#51).
/// </summary>
public class PhysicalConstraints
{
	/// <summary>
	/// Strict-positive lower bound. When set (typically to <c>"0"</c>), the value must be
	/// strictly greater than this number after conversion to the SI base unit.
	/// </summary>
	public string MinExclusive { get; set; } = string.Empty;
}

/// <summary>
/// Definition of a mathematical relationship between dimensions.
/// </summary>
public class RelationshipDefinition
{
	public string Other { get; set; } = string.Empty;
	public string Result { get; set; } = string.Empty;

	/// <summary>
	/// Optional explicit list of vector forms (0..4) at which this relationship should
	/// emit operators. When empty, the generator uses sensible defaults from the
	/// relationship kind: <c>integrals</c>/<c>derivatives</c> default to all common forms,
	/// <c>dotProducts</c> to V1+, <c>crossProducts</c> to V3 only. When set, missing forms
	/// on either side surface as <c>SEM003</c> diagnostics instead of being silently dropped.
	/// </summary>
	public List<int> Forms { get; set; } = [];

	/// <summary>
	/// Whether the angle axis is left out when the declared result is checked against the operands,
	/// for a rotational relationship whose radian goes nowhere. The other seven axes still have to
	/// agree.
	/// </summary>
	public bool DropsAngle { get; set; }
}
