// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.Semantics.Vocabulary;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

/// <summary>
/// How a quantity is bounded below.
/// </summary>
internal enum Magnitude
{
	/// <summary>A signed value: a component of a vector, or a scale that runs both ways.</summary>
	Signed,

	/// <summary>A magnitude, which cannot be negative.</summary>
	NonNegative,

	/// <summary>A magnitude for which zero is unphysical too, like a wavelength or a half-life.</summary>
	Positive,
}

/// <summary>
/// One generated quantity class.
/// </summary>
/// <param name="Name">What it is called, which is what <c>dimensions.json</c> calls it.</param>
/// <param name="Description">What it is, for the generated documentation comment.</param>
/// <param name="Dimension">Its exponents.</param>
/// <param name="Refines">The base it widens into, or null when it is the base.</param>
/// <param name="Magnitude">How it is bounded below.</param>
/// <param name="Form">
/// How many components it has: zero for a magnitude, one for a signed scalar, and two to four for
/// a vector.
/// </param>
/// <param name="MagnitudeType">
/// The name of the same dimension's magnitude form, which is what <c>magnitude()</c> answers with.
/// </param>
/// <param name="Owner">
/// The dimension that declares it, as <c>dimensions.json</c> names it.
/// </param>
/// <remarks>
/// <paramref name="Owner"/> is the one field here that is not physics: the exponents already say
/// what the quantity <em>is</em>, and the name of the entry it was read from says nothing further
/// about it. It is carried because a target spells a quantity using things the vocabulary has no
/// opinion on -- which units it can be built from, what its symbol is -- and those live on the
/// reader's own model of the dimension. Without a way back to that entry a consumer has to
/// rediscover which dimension produced a type, which is the drift this exists to stop.
/// </remarks>
internal sealed record QuantityType(
	string Name,
	string Description,
	DimensionVector Dimension,
	string? Refines,
	Magnitude Magnitude,
	int Form,
	string MagnitudeType,
	string Owner)
{
	/// <summary>Gets a value indicating whether this holds several components rather than one.</summary>
	internal bool IsVector => Form >= 2;
}

/// <summary>
/// What combining two quantities produces.
/// </summary>
internal enum RelationshipKind
{
	/// <summary>The left operand multiplied by the right.</summary>
	Product,

	/// <summary>The left operand divided by the right.</summary>
	Quotient,

	/// <summary>Two vectors reduced to how much of one lies along the other.</summary>
	Dot,

	/// <summary>Two three-component vectors combined into the one perpendicular to both.</summary>
	Cross,
}

/// <summary>
/// One generated operator: two quantities in, a named quantity out.
/// </summary>
/// <param name="Left">
/// The type on the left, with <paramref name="Form"/> components unless
/// <paramref name="RightCarriesForm"/> says the right has them.
/// </param>
/// <param name="Right">
/// The type on the right. For a product or a quotient one operand is always a magnitude, because
/// scaling a vector is the only way those reach the vector forms, and for a quotient it is always
/// this one; for a cross product it has as many components as the left.
/// </param>
/// <param name="Result">The type produced.</param>
/// <param name="Kind">How the two are combined.</param>
/// <param name="Form">How many components the result has, and the operand that carries them.</param>
/// <param name="RightCarriesForm">
/// Whether a product's components are the right operand's: <c>Mass * Acceleration3D</c>, where the
/// dimension that declares the relationship is the magnitude. Never set at the magnitude form,
/// where neither operand carries anything the other does not.
/// </param>
/// <param name="DropsAngle">
/// Whether the operands' angle has to be left out for the result to follow. A target that checks
/// the exponents itself, as the C++ projection does, has to say so where it writes the operator.
/// </param>
internal sealed record QuantityRelationship(
	string Left,
	string Right,
	string Result,
	RelationshipKind Kind,
	int Form,
	bool RightCarriesForm = false,
	bool DropsAngle = false)
{
	/// <summary>Gets the operator's symbol, or the function's name when it has no symbol.</summary>
	/// <remarks>
	/// A dot and a cross product are calls rather than operators in every target that has them,
	/// which is why they are named here rather than spelled.
	/// </remarks>
	internal string Symbol => Kind switch
	{
		RelationshipKind.Product => "*",
		RelationshipKind.Quotient => "/",
		RelationshipKind.Cross => "cross",
		_ => "dot",
	};

	/// <summary>Gets a value indicating whether this is spelled as an operator rather than a call.</summary>
	internal bool IsOperator => Kind is RelationshipKind.Product or RelationshipKind.Quotient;

	/// <inheritdoc />
	public override string ToString() =>
		IsOperator ? $"{Left} {Symbol} {Right} -> {Result}" : $"{Symbol}({Left}, {Right}) -> {Result}";
}

/// <summary>
/// Why something the metadata asked for was refused.
/// </summary>
/// <remarks>
/// Carried so a consumer can report each kind the way it already reports that kind. The C#
/// generator has a diagnostic per kind — SEM001 for an unknown dimension, SEM003 for a missing
/// vector form, SEM002 for a dimension with no magnitude form, and SEM008 for the two the
/// exponents refuse — and switches on this to pick between them; the C++ projection prints all of
/// them together, having no other channel.
/// </remarks>
internal enum VocabularyIssueKind
{
	/// <summary>A relationship names a dimension the metadata does not declare.</summary>
	UnknownDimension,

	/// <summary>A dimension declares no magnitude form, so its other forms have nothing to measure against.</summary>
	NoMagnitudeForm,

	/// <summary>The exponents contradict the declared result.</summary>
	NotDimensionallyTrue,

	/// <summary>The value is signed and the declared result is a magnitude, which cannot hold one.</summary>
	SignedResultInMagnitudeForm,

	/// <summary>A relationship names a vector form a participant does not declare.</summary>
	MissingVectorForm,
}

/// <summary>
/// Which part of the metadata a refusal is about, in the metadata's own names.
/// </summary>
/// <param name="Owner">The dimension whose entry declares the relationship.</param>
/// <param name="Other">The dimension on the other side of the operator.</param>
/// <param name="Result">The dimension the operator claims to produce.</param>
/// <param name="Kind">How the two were to be combined.</param>
/// <param name="Offending">
/// The name the refusal is about: the one that could not be resolved, or the one that does not
/// declare the form. Empty when the refusal is about the relationship as a whole rather than about
/// one of its names.
/// </param>
/// <param name="Form">The form asked for, or -1 when the refusal is not about a form.</param>
/// <remarks>
/// <see cref="VocabularyIssue.Reason"/> is prose, which is all a consumer that prints its refusals
/// needs. One that reports them as compiler diagnostics needs the pieces back: a message with the
/// names in their own fields, and a position in the file to point at, which it finds by searching
/// for the text it already knows. Re-parsing the prose to recover them would be the same drift in
/// a new place.
/// </remarks>
internal sealed record IssueSite(
	string Owner,
	string Other,
	string Result,
	RelationshipKind Kind,
	string Offending,
	int Form);

/// <summary>
/// Something the metadata says that will not be emitted, and why.
/// </summary>
/// <param name="Kind">Which kind of problem it is, so a consumer can report only what it needs to.</param>
/// <param name="Subject">What was refused, named the way the metadata names it.</param>
/// <param name="Reason">Why, in terms a person editing the metadata can act on.</param>
/// <param name="Site">
/// Where it came from, for a consumer that reports it against the file. Null when the refusal is
/// about a dimension rather than about a relationship, which is the <see
/// cref="VocabularyIssueKind.NoMagnitudeForm"/> case.
/// </param>
internal sealed record VocabularyIssue(
	VocabularyIssueKind Kind,
	string Subject,
	string Reason,
	IssueSite? Site = null)
{
	/// <inheritdoc />
	public override string ToString() => $"{Subject}: {Reason}";
}

/// <summary>
/// The metadata, resolved into the quantities and operators it describes, with everything it
/// cannot honour separated out rather than silently dropped.
/// </summary>
/// <remarks>
/// The separation is the point. A relationship is a claim -- <c>Force * Length -&gt; Torque</c> --
/// and the exponents are what check it. A claim the exponents contradict is refused by name, with
/// the two dimensions written out, because the alternative is an operator that compiles and
/// computes the wrong physics.
/// <para>
/// That check earned its keep immediately: it found that
/// <c>Sensitivity * Pressure -&gt; ElectricPotential</c> had been wrong since before angle existed,
/// which had never been noticed, because nothing had ever multiplied the exponents out.
/// </para>
/// <para>
/// The rotational relationships are the ones it cannot settle. <c>r x F</c> needs torque to have no
/// angle in it and <c>tau . theta</c> needs it to have one, so they are let past the angle axis one
/// at a time, by <see cref="RelationshipDeclaration.DropsAngle"/>, and are held to the other seven.
/// </para>
/// <para>
/// The exponents are not the only thing that can make a claim unkeepable, and the vector forms
/// brought the second kind: a magnitude cannot be negative, so a relationship whose value is
/// signed but whose declared result is a magnitude is refused for that reason instead. A dot
/// product is the case in the metadata. The message says the same two things either way -- what is
/// wrong, and what would fix it.
/// </para>
/// <para>
/// This is shared source rather than a project of its own, compiled into both the C# source
/// generator and the C++ projection. See the README beside it for why, and for what that costs.
/// </para>
/// </remarks>
internal sealed class QuantityVocabulary
{
	private QuantityVocabulary(
		IReadOnlyList<QuantityType> types,
		IReadOnlyList<QuantityRelationship> relationships,
		IReadOnlyList<VocabularyIssue> refused)
	{
		Types = types;
		Relationships = relationships;
		Refused = refused;
	}

	/// <summary>Gets every class to generate, in the order the metadata declares them.</summary>
	internal IReadOnlyList<QuantityType> Types { get; }

	/// <summary>Gets every operator to generate.</summary>
	internal IReadOnlyList<QuantityRelationship> Relationships { get; }

	/// <summary>Gets what the metadata asked for and did not get.</summary>
	internal IReadOnlyList<VocabularyIssue> Refused { get; }

	/// <summary>
	/// Resolves the metadata.
	/// </summary>
	/// <param name="dimensions">The dimensions, as each reader projects them.</param>
	/// <returns>The vocabulary, and everything refused.</returns>
	internal static QuantityVocabulary FromDimensions(IReadOnlyList<DimensionDeclaration> dimensions)
	{
		List<QuantityType> types = [];
		List<VocabularyIssue> refused = [];

		Dictionary<string, DimensionVector> byDimensionName = [];
		Dictionary<string, DimensionDeclaration> declarations = [];

		foreach (DimensionDeclaration dimension in dimensions)
		{
			DimensionVector exponents = DimensionVector.FromFormula(dimension.Formula);
			byDimensionName[dimension.Name] = exponents;
			declarations[dimension.Name] = dimension;

			FormDeclaration? magnitude = dimension.Form(0);
			if (magnitude is null || string.IsNullOrEmpty(magnitude.Base))
			{
				// Every other form reports its length through this one, so a dimension without it
				// has nothing for the vector forms to answer with either.
				refused.Add(new VocabularyIssue(
					VocabularyIssueKind.NoMagnitudeForm,
					dimension.Name,
					"has no vector0 form, so it has no magnitude type to generate."));
				continue;
			}

			for (int form = 0; form < DimensionDeclaration.FormCount; form++)
			{
				types.AddRange(Declared(dimension, form, exponents, magnitude.Base));
			}
		}

		List<QuantityRelationship> relationships =
			[.. ResolveRelationships(dimensions, byDimensionName, declarations, refused)];

		return new QuantityVocabulary(
			new ReadOnlyCollection<QuantityType>(types),
			new ReadOnlyCollection<QuantityRelationship>(relationships),
			new ReadOnlyCollection<VocabularyIssue>(refused));
	}

	/// <summary>
	/// One dimension's classes at one form: the base, and each name that refines it.
	/// </summary>
	/// <remarks>
	/// Only the magnitude form is bounded below, and that is the whole reason the forms are
	/// separate types rather than one type used several ways: a <c>Speed</c> cannot be negative and
	/// a component of a <c>Velocity3D</c> obviously can. A stricter floor declared on an overload
	/// belongs to the magnitude for the same reason -- a wavelength is never zero, but a component
	/// of a displacement along one axis routinely is.
	/// </remarks>
	private static IEnumerable<QuantityType> Declared(
		DimensionDeclaration dimension,
		int form,
		DimensionVector exponents,
		string magnitudeType)
	{
		FormDeclaration? declared = dimension.Form(form);
		if (declared is null || string.IsNullOrEmpty(declared.Base))
		{
			yield break;
		}

		yield return new QuantityType(
			declared.Base,
			Describe(dimension.Name, form),
			exponents,
			Refines: null,
			form == 0 ? Magnitude.NonNegative : Magnitude.Signed,
			form,
			magnitudeType,
			dimension.Name);

		foreach (OverloadDeclaration overload in declared.Overloads)
		{
			yield return new QuantityType(
				overload.Name,
				overload.Description,
				exponents,
				Refines: declared.Base,
				BoundOf(form, overload),
				form,
				magnitudeType,
				dimension.Name);
		}
	}

	/// <summary>
	/// How far down an overload is bounded.
	/// </summary>
	/// <param name="form">How many components the form has.</param>
	/// <param name="overload">The overload being declared.</param>
	/// <returns>Its lower bound.</returns>
	/// <remarks>
	/// Only the magnitude form is bounded below at all, which is the whole reason the forms are
	/// separate types: a component of a vector is signed whatever the overload asked for, so a
	/// stricter floor declared on one applies to the magnitude and to nothing else.
	/// </remarks>
	private static Magnitude BoundOf(int form, OverloadDeclaration overload)
	{
		if (form != 0)
		{
			return Magnitude.Signed;
		}

		return overload.IsStrictlyPositive ? Magnitude.Positive : Magnitude.NonNegative;
	}

	private static string Describe(string dimension, int form) => form switch
	{
		0 => $"The magnitude of {Article(dimension)} {Spaced(dimension)}.",
		1 => $"A signed {Spaced(dimension)} along one axis.",
		_ => $"{CapitalisedArticle(dimension)} {Spaced(dimension)} in {form.ToString(CultureInfo.InvariantCulture)} dimensions.",
	};

	private static IEnumerable<QuantityRelationship> ResolveRelationships(
		IReadOnlyList<DimensionDeclaration> dimensions,
		IReadOnlyDictionary<string, DimensionVector> byDimensionName,
		IReadOnlyDictionary<string, DimensionDeclaration> declarations,
		List<VocabularyIssue> refused)
	{
		foreach (DimensionDeclaration dimension in dimensions)
		{
			IEnumerable<(RelationshipDeclaration Declared, RelationshipKind Kind)> declared =
			[
				.. dimension.Integrals.Select(relationship => (relationship, RelationshipKind.Product)),
				.. dimension.Derivatives.Select(relationship => (relationship, RelationshipKind.Quotient)),
				.. dimension.DotProducts.Select(relationship => (relationship, RelationshipKind.Dot)),
				.. dimension.CrossProducts.Select(relationship => (relationship, RelationshipKind.Cross)),
			];

			foreach ((RelationshipDeclaration relationship, RelationshipKind kind) in declared)
			{
				foreach (QuantityRelationship resolved in
					Resolve(dimension, relationship, kind, byDimensionName, declarations, refused))
				{
					yield return resolved;
				}
			}
		}
	}

	/// <summary>
	/// One declared relationship, at every form it reaches.
	/// </summary>
	/// <remarks>
	/// The dimensional check does not depend on the form -- the exponents of a <c>Velocity3D</c>
	/// are the exponents of a <c>Speed</c> -- so it happens once, before the forms are walked. A
	/// claim that is not dimensionally true is one refusal rather than five.
	/// <para>
	/// A relationship that declares <c>dropsAngle</c> is checked on the other seven axes, so the
	/// exception is for the radian and not for the check: a mistake in a mass or a length is
	/// refused in a rotational relationship as it is anywhere else.
	/// </para>
	/// </remarks>
	private static List<QuantityRelationship> Resolve(
		DimensionDeclaration dimension,
		RelationshipDeclaration relationship,
		RelationshipKind kind,
		IReadOnlyDictionary<string, DimensionVector> byDimensionName,
		IReadOnlyDictionary<string, DimensionDeclaration> declarations,
		List<VocabularyIssue> refused)
	{
		string subject = Subject(dimension.Name, relationship, kind);

		foreach (string named in (string[])[relationship.Other, relationship.Result])
		{
			if (!byDimensionName.ContainsKey(named))
			{
				// The same gap SEM001 reports.
				refused.Add(new VocabularyIssue(
					VocabularyIssueKind.UnknownDimension,
					subject,
					$"names '{named}', which dimensions.json does not declare.",
					Site(dimension.Name, relationship, kind, named)));
				return [];
			}
		}

		DimensionVector left = byDimensionName[dimension.Name];
		DimensionVector right = byDimensionName[relationship.Other];
		DimensionVector result = byDimensionName[relationship.Result];

		DimensionVector combined = kind == RelationshipKind.Quotient ? left - right : left + right;
		bool follows = relationship.DropsAngle
			? combined.WithoutAngle().Equals(result.WithoutAngle())
			: combined.Equals(result);

		if (!follows)
		{
			refused.Add(new VocabularyIssue(
				VocabularyIssueKind.NotDimensionallyTrue,
				subject,
				$"is not dimensionally true: {left} {(kind == RelationshipKind.Quotient ? "/" : "*")} {right} is {combined}, and {relationship.Result} is {result}.",
				Site(dimension.Name, relationship, kind, string.Empty)));
			return [];
		}

		// A dot product answers with a signed value -- a force opposing a displacement does
		// negative work -- and the metadata names a magnitude for its result, which cannot hold
		// one. No spelling fixes that: the result needs a signed form to land in.
		if (kind == RelationshipKind.Dot)
		{
			refused.Add(new VocabularyIssue(
				VocabularyIssueKind.SignedResultInMagnitudeForm,
				subject,
				$"reduces to a signed value -- two vectors that oppose each other give a negative one -- and '{relationship.Result}' declares only a magnitude form, which cannot be negative. A vector1 form on it is what would let this be generated.",
				Site(dimension.Name, relationship, kind, relationship.Result)));
			return [];
		}

		return At(subject, dimension.Name, relationship, kind, declarations, refused);
	}

	/// <summary>
	/// The forms one relationship is emitted at.
	/// </summary>
	/// <remarks>
	/// A product or a quotient carries its form on one operand and the result, with the other
	/// operand always a magnitude: a <c>Velocity3D</c> times a <c>Duration</c> is a
	/// <c>Displacement3D</c>, and there is no reading in which the duration has three components.
	/// For a product that operand can be either one, because which dimension declares a
	/// relationship is a matter of where it was written down: <c>Mass * Acceleration -&gt; Force</c>
	/// is declared on the mass, which has no direction, and it is the acceleration that carries the
	/// components (#505). A quotient has only the left, because dividing by a vector means nothing.
	/// A cross product is the other shape -- three components on all three sides -- and is defined
	/// in three dimensions and nowhere else, which is why it defaults to that one form rather than
	/// to all of them.
	/// <para>
	/// When the metadata lists forms explicitly, a form a participant does not declare is refused
	/// by name; when it lists none, the relationship is emitted at whatever forms the participants
	/// share and saying nothing about the rest is the intended answer. That is the same split
	/// <c>SEM003</c> makes.
	/// </para>
	/// </remarks>
	private static List<QuantityRelationship> At(
		string subject,
		string self,
		RelationshipDeclaration relationship,
		RelationshipKind kind,
		IReadOnlyDictionary<string, DimensionDeclaration> declarations,
		List<VocabularyIssue> refused)
	{
		bool crossed = kind == RelationshipKind.Cross;
		IReadOnlyList<int> wanted = Wanted(relationship, crossed);

		List<QuantityRelationship> emitted = [];

		foreach (int form in wanted)
		{
			// The right operand of a cross product has the same shape as the left; of a product or
			// a quotient it is the magnitude the vector is scaled by.
			string? leftType = Base(declarations, self, form);
			string? rightType = Base(declarations, relationship.Other, crossed ? form : 0);
			string? resultType = Base(declarations, relationship.Result, form);

			QuantityRelationship? scaled = kind == RelationshipKind.Product && form > 0
				? CarriedByTheRight(self, relationship, form, declarations)
				: null;

			if (scaled is not null)
			{
				emitted.Add(scaled);
			}

			if (leftType is null || rightType is null || resultType is null)
			{
				if (relationship.Forms.Count > 0 && scaled is null)
				{
					// The same gap SEM003 reports: a form asked for by name that one of the
					// participants does not have. One refusal per participant rather than one
					// naming them together, because each is its own thing to go and declare, and
					// a consumer reporting these as diagnostics has a single name to put in each
					// message rather than a list to phrase around.
					foreach (string missing in Missing(declarations, form, self, relationship, crossed))
					{
						refused.Add(new VocabularyIssue(
							VocabularyIssueKind.MissingVectorForm,
							subject,
							$"is declared at vector{form.ToString(CultureInfo.InvariantCulture)}, which {missing} does not declare.",
							Site(self, relationship, kind, missing, form)));
					}
				}

				continue;
			}

			emitted.Add(new QuantityRelationship(leftType, rightType, resultType, kind, form, DropsAngle: relationship.DropsAngle));
		}

		return emitted;
	}

	/// <summary>
	/// A product whose components are the right operand's, when the participants have the forms.
	/// </summary>
	/// <param name="self">The dimension that declares the relationship, taken at its magnitude.</param>
	/// <param name="relationship">The declared relationship.</param>
	/// <param name="form">How many components the right operand and the result need.</param>
	/// <param name="declarations">Every dimension, by name.</param>
	/// <returns>The relationship, or null when a participant does not declare the form it needs.</returns>
	/// <remarks>
	/// Null rather than a refusal, because the same relationship is tried with the left operand
	/// carrying the form too and one of the two reaching it is enough. A refusal is for a form that
	/// was asked for by name and that neither reaches.
	/// </remarks>
	private static QuantityRelationship? CarriedByTheRight(
		string self,
		RelationshipDeclaration relationship,
		int form,
		IReadOnlyDictionary<string, DimensionDeclaration> declarations)
	{
		string? magnitude = Base(declarations, self, 0);
		string? carrier = Base(declarations, relationship.Other, form);
		string? result = Base(declarations, relationship.Result, form);

		return magnitude is null || carrier is null || result is null
			? null
			: new QuantityRelationship(magnitude, carrier, result, RelationshipKind.Product, form, RightCarriesForm: true, relationship.DropsAngle);
	}

	/// <summary>
	/// The forms a relationship asks to be emitted at.
	/// </summary>
	/// <param name="relationship">The declared relationship.</param>
	/// <param name="crossed">Whether it is a cross product.</param>
	/// <returns>The forms, in the order they should be walked.</returns>
	/// <remarks>
	/// An explicit list is taken as it stands. With none, a cross product defaults to three
	/// components and nothing else, because that is where a cross product exists; everything else
	/// defaults to every form and lets the participants decide which of them it reaches.
	/// </remarks>
	private static IReadOnlyList<int> Wanted(RelationshipDeclaration relationship, bool crossed)
	{
		if (relationship.Forms.Count > 0)
		{
			return [.. relationship.Forms];
		}

		return crossed ? [3] : [.. Enumerable.Range(0, DimensionDeclaration.FormCount)];
	}

	/// <summary>
	/// The participants that cannot supply the form a relationship was declared at.
	/// </summary>
	/// <remarks>
	/// Each participant is checked at the form it actually has to supply, which is not the same
	/// form for all three: the right operand of a product or a quotient is the magnitude the
	/// vector is scaled by, so what it needs is a <c>vector0</c>, however many components the
	/// relationship is declared at. Checking it at the declared form instead would refuse
	/// <c>Velocity3D * Duration</c> for the absence of a three-component duration, which is not a
	/// thing to go and declare.
	/// </remarks>
	private static IEnumerable<string> Missing(
		IReadOnlyDictionary<string, DimensionDeclaration> declarations,
		int form,
		string self,
		RelationshipDeclaration relationship,
		bool crossed)
	{
		(string Name, int At)[] participants =
		[
			(self, form),
			(relationship.Other, crossed ? form : 0),
			(relationship.Result, form),
		];

		return participants
			.Where(participant => Base(declarations, participant.Name, participant.At) is null)
			.Select(participant => participant.Name)
			.Distinct(StringComparer.Ordinal);
	}

	/// <summary>
	/// Where a refusal about one relationship came from.
	/// </summary>
	/// <param name="owner">The dimension whose entry declares it.</param>
	/// <param name="relationship">The relationship itself.</param>
	/// <param name="kind">How its two operands were to be combined.</param>
	/// <param name="offending">
	/// The name the refusal is about, or empty when it is about the relationship as a whole.
	/// </param>
	/// <param name="form">The form asked for, or -1 when the refusal is not about a form.</param>
	/// <returns>The site.</returns>
	private static IssueSite Site(
		string owner,
		RelationshipDeclaration relationship,
		RelationshipKind kind,
		string offending,
		int form = -1) =>
		new(owner, relationship.Other, relationship.Result, kind, offending, form);

	private static string? Base(IReadOnlyDictionary<string, DimensionDeclaration> declarations, string dimension, int form)
	{
		string? name = declarations.TryGetValue(dimension, out DimensionDeclaration? declared)
			? declared.Form(form)?.Base
			: null;
		return string.IsNullOrEmpty(name) ? null : name;
	}

	private static string Subject(string self, RelationshipDeclaration relationship, RelationshipKind kind) => kind switch
	{
		RelationshipKind.Product => $"{self} * {relationship.Other} -> {relationship.Result}",
		RelationshipKind.Quotient => $"{self} / {relationship.Other} -> {relationship.Result}",
		RelationshipKind.Cross => $"cross({self}, {relationship.Other}) -> {relationship.Result}",
		_ => $"dot({self}, {relationship.Other}) -> {relationship.Result}",
	};

	/// <summary>
	/// Splits a PascalCase dimension name for prose, so a comment reads "an angular velocity"
	/// rather than "an AngularVelocity".
	/// </summary>
	private static string Spaced(string name) =>
		string.Concat(name.Select((character, index) =>
			index > 0 && char.IsUpper(character) && !char.IsUpper(name[index - 1])
				? $" {char.ToLowerInvariant(character)}"
				: $"{(index == 0 ? char.ToLowerInvariant(character) : character)}"));

	/// <summary>
	/// Whether a dimension's name takes "an" rather than "a".
	/// </summary>
	/// <remarks>
	/// A pattern over the character rather than a lookup in a string, which is what keeps this
	/// inside netstandard2.0's surface: <c>string.Contains(char)</c> arrived later, and the
	/// <c>IndexOf</c> that netstandard2.0 does have is what CA2249 objects to. Dimension names are
	/// PascalCase, so only the upper-case vowels can appear first.
	/// </remarks>
	private static bool StartsWithVowel(string name) =>
		name.Length > 0 && name[0] is 'A' or 'E' or 'I' or 'O' or 'U';

	private static string Article(string name) => StartsWithVowel(name) ? "an" : "a";

	private static string CapitalisedArticle(string name) => StartsWithVowel(name) ? "An" : "A";
}
