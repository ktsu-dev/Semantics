# Complete Semantics Library Guide

ktsu.Semantics is a .NET library for replacing primitive obsession with strongly-typed, self-validating domain models. It has five pillars:

- **Semantic Strings** — type-safe string wrappers with attribute-driven validation, plus ready-made identifier types in `ktsu.Semantics.Strings.Identifiers`.
- **Semantic Paths** — polymorphic file system path types with rich operations.
- **Semantic Quantities** — a metadata-generated, type-safe physics system built on a unified vector model.
- **Semantic Music** — immutable musical value types and an analysis layer for harmony and song structure.
- **Semantic Color** — a physically-grounded color type with perceptual operations and accessibility checks.

All five share a runtime philosophy: validate at construction time, fail fast with `ArgumentException`, and never let an invalid value into the type.

## Document map

| Topic | Doc |
|---|---|
| Architecture (strings/paths/validation) | `architecture.md` |
| Architecture (semantic quantities) | `strategy-unified-vector-quantities.md` |
| Source-generator workflow | `physics-generator.md` |
| Validation attribute reference | `validation-reference.md` |
| Advanced patterns | `advanced-usage.md` |
| Physics quick reference by dimension | `physics-domains-guide.md` |
| Identifier types | `../Semantics.Strings.Identifiers/README.md` |
| Music value types and analysis | `../Semantics.Music/README.md` |
| Color | `../Semantics.Color/README.md` |

## Semantic strings

Define a strongly-typed string by deriving from `SemanticString<TSelf>` and decorating with validation attributes:

```csharp
[IsEmailAddress]
public sealed record EmailAddress : SemanticString<EmailAddress> { }

[StartsWith("USER_"), HasNonWhitespaceContent]
public sealed record UserId : SemanticString<UserId> { }
```

Construction goes through one of:

```csharp
// Direct, type-inferred
var email  = EmailAddress.Create("user@example.com");
var userId = UserId.Create("USER_12345");

// From char span / array
var email2 = EmailAddress.Create("user@example.com".AsSpan());

// Explicit cast
var email3 = (EmailAddress)"user@example.com";

// Safe creation
if (EmailAddress.TryCreate("maybe@invalid", out EmailAddress? safeEmail)) { /* … */ }
```

Compile-time safety prevents the classic mix-up:

```csharp
public void SendWelcomeEmail(EmailAddress to, UserId userId) { … }
// SendWelcomeEmail(userId, email);  // ❌ won't compile
```

Validation runs through the strategy/rule pipeline — see `architecture.md` and `validation-reference.md`.

### Factory pattern (DI)

Use `SemanticStringFactory<T>` when you want to inject construction:

```csharp
services.AddTransient<ISemanticStringFactory<EmailAddress>, SemanticStringFactory<EmailAddress>>();

public class UserService(ISemanticStringFactory<EmailAddress> emails)
{
    public Task<User> CreateUserAsync(string raw) =>
        emails.TryCreate(raw, out var email)
            ? Task.FromResult(new User(email))
            : throw new ArgumentException("invalid email");
}
```

### Ready-made identifiers

`ktsu.Semantics.Strings.Identifiers` ships common identifiers as semantic strings. Each normalizes its input, then validates structure and check digits on construction:

| Type | Normalization | Validation |
|---|---|---|
| `Uuid` | Trim, strip wrapping `{}` / `()`, lowercase | Canonical 8-4-4-4-12 hex |
| `Ulid` | Trim, uppercase | 26 Crockford base32 characters, first character `0`-`7` |
| `Iban` | Strip whitespace, uppercase | Length 15-34, country and check prefix, ISO 7064 mod-97-10 checksum |
| `Isbn` | Strip `-` and whitespace, uppercase | ISBN-10 (mod-11) or ISBN-13 (mod-10) |
| `CreditCardNumber` | Strip whitespace and hyphens | 13-19 digits, Luhn checksum |
| `JwtToken` | None | Three base64url segments with a JSON-delimited header and payload (structural only, the signature is not verified) |

```csharp
using ktsu.Semantics.Strings.Identifiers;

Uuid id = Uuid.Create("123E4567-E89B-12D3-A456-426614174000"); // canonicalised to lowercase
Iban iban = Iban.Create("GB82 WEST 1234 5698 7654 32");        // whitespace stripped, mod-97 validated
```

Each type has a matching attribute (`[IsUuid]`, `[IsUlid]`, `[IsIban]`, `[IsIsbn]`, `[IsCreditCardNumber]`, `[IsJwtToken]`) for use on your own semantic strings. The limits of each check are listed in the package README.

## Semantic paths

Paths are a separate hierarchy on top of `SemanticString<TSelf>`. Everything is a record so equality and immutability come for free.

```
IPath
├── IAbsolutePath          ├── IFilePath
├── IRelativePath          └── IDirectoryPath
├── IAbsoluteFilePath  : IFilePath, IAbsolutePath
├── IRelativeFilePath  : IFilePath, IRelativePath
├── IAbsoluteDirectoryPath : IDirectoryPath, IAbsolutePath
└── IRelativeDirectoryPath : IDirectoryPath, IRelativePath

IFileName, IFileExtension  // separate hierarchies for non-path components
```

```csharp
var configFile = AbsoluteFilePath.Create(@"C:\app\config.json");

configFile.FileName;       // config.json
configFile.FileExtension;  // .json
configFile.DirectoryPath;  // C:\app
configFile.Exists;         // bool

// Polymorphic collections
List<IPath> all = [
    AbsoluteFilePath.Create(@"C:\data.txt"),
    RelativeDirectoryPath.Create(@"logs\app"),
    FilePath.Create(@"document.pdf")
];

var files     = all.OfType<IFilePath>().ToList();
var absolutes = all.OfType<IAbsolutePath>().ToList();
```

### Conversion API

- `AsAbsolute()` — using current working directory.
- `AsAbsolute(baseDirectory)` — using a specific base.
- `AsRelative(baseDirectory)` — relative against a base.

## Semantic quantities

The physics system is **metadata-driven**: the source of truth is `Semantics.SourceGenerators/Metadata/dimensions.json`, and the Roslyn generator emits one record per quantity into `Semantics.Quantities/Generated/`.

### The unified vector model

Every quantity is a vector. Direction-space dimensionality is part of the type:

| Form | Sign | Examples |
|---|---|---|
| `IVector0<TSelf, T>` (magnitude) | `>= 0` | `Speed`, `Mass`, `Energy`, `Distance`, `Area` |
| `IVector1<TSelf, T>` (signed 1D) | signed | `Velocity1D`, `Force1D`, `Temperature`, `ElectricCharge` |
| `IVector2<TSelf, T>` (2D) | per-component | `Velocity2D`, `Force2D`, `Acceleration2D` |
| `IVector3<TSelf, T>` (3D) | per-component | `Velocity3D`, `Force3D`, `Position3D` |
| `IVector4<TSelf, T>` | per-component | reserved (relativistic / spacetime) |

`IVectorN.Magnitude()` (for N >= 1) returns the corresponding `IVector0`.

The model and its rationale live in `strategy-unified-vector-quantities.md`. Rules of thumb:

- A `Vector0` is *always* non-negative. `Speed.FromMeterPerSecond(-1)` throws, as does scaling a `Vector0` by a negative number, and a `Vector0` has no unary `-`. `Create` is the unguarded primitive the generated code builds on, and does not check.
- `V0 - V0` returns the same `V0` of `T.Abs(a - b)` (signed subtraction must use V1 explicitly).
- A semantic overload (e.g. `Weight` over `ForceMagnitude`) implicitly widens to its base; narrowing is explicit.
- All values are stored in SI base units.

### Creating quantities

```csharp
// Vector0 — magnitudes (non-negative)
var speed     = Speed<double>.FromMeterPerSecond(15.0);
var mass      = Mass<double>.FromKilogram(10.0);
var distance  = Distance<double>.FromMeter(5.0);
var energy    = Energy<double>.FromJoule(1_000.0);

// Vector1 — signed scalar
var v1        = Velocity1D<double>.FromMeterPerSecond(-3.5);
var temp      = Temperature<double>.FromKelvin(300.0);

// Vector3 — directional (object-initializer with X/Y/Z components)
var force3d   = new Force3D<double>        { X = 0.0, Y = 0.0, Z = -9.8 };
var disp3d    = new Displacement3D<double> { X = 3.0, Y = 4.0, Z =  0.0 };
```

### Operators and dimensional analysis

Cross-dimensional operators are declared in `dimensions.json` and emitted automatically:

```csharp
// V0 × V0 (magnitudes)
var force      = mass * AccelerationMagnitude<double>.FromMeterPerSecondSquared(9.8); // Mass × Accel = Force
var work       = ForceMagnitude<double>.FromNewton(10.0) * distance;                  // F·d = Energy
var power      = work / Duration<double>.FromSecond(2.0);                             // W/t = Power

// Vector ops
var workScalar = (force3d.X * disp3d.X) + (force3d.Y * disp3d.Y) + (force3d.Z * disp3d.Z); // signed work, a bare number
var torque     = disp3d.Cross(force3d);                        // Torque3D (V3), r × F
var magnitude  = disp3d.Magnitude();                           // Length (V0, always >= 0)

// Type safety
// var nope = force + temp;   // ❌ compiler error
```

### Semantic overloads

Several dimensions declare narrower-named overloads with implicit widening:

```csharp
var w   = Weight<double>.From(force);                   // Weight is a ForceMagnitude
var fm  = ForceMagnitude<double>.From(w);               // implicit widening also OK
var d   = Distance<double>.FromMeter(10.0);
var rad = Radius<double>.From(d);
var dia = rad.ToDiameter();                             // 20m via metadata-defined relationship
```

Overload preservation: `Weight + Weight => Weight`, but `Weight + Drag => ForceMagnitude` (narrowest-shared base).

### Physical constants

Centralised, generated, and generic over storage type:

```csharp
var c   = PhysicalConstants.Generic.SpeedOfLight<double>();         // 299_792_458 m/s
var h   = PhysicalConstants.Generic.PlanckConstant<double>();
var R   = PhysicalConstants.Generic.GasConstant<decimal>();
var ftM = PhysicalConstants.Conversion.FeetToMeters<double>();      // 0.3048
```

Each constant is parsed from its metadata literal directly into `T` and cached per closed generic type. Constants are also reachable by domain: `PhysicalConstants.Fundamental.SpeedOfLight<double>()`.

### Adding new dimensions / overloads / relationships

Edit `dimensions.json` and rebuild — see `physics-generator.md` for the full schema and an end-to-end walk-through.

## Semantic music

`ktsu.Semantics.Music` provides immutable, validated musical value types: `Pitch`, `PitchClass`, `Interval`, `Scale`, `Mode`, `Chord`, `Key`, `Duration`, `TimeSignature`, `Tempo` and `Velocity`. Chords parse from and write back to chord symbols, and voice into pitches. It is pure logic with no I/O, and the pitch convention is MIDI 60 = C4.

### Harmonic analysis

A `Progression` is a timed sequence of chords, parsed from chart-style text. It infers its key and analyses itself against a key:

```csharp
using ktsu.Semantics.Music;

Progression prog = Progression.Parse("4/4  Dm7 / / / | G7 / / / | Cmaj7 / / / | Cmaj7 / / /");

Key key = prog.InferKey()!;                                   // C major
IReadOnlyList<string> roman = prog.RomanNumerals(key);        // ii7, V7, Imaj7, Imaj7
IReadOnlyList<HarmonicFunction> fns = prog.Functions(key);    // Predominant, Dominant, Tonic, Tonic
IReadOnlyList<CadenceInstance> cadences = prog.Cadences(key); // Authentic at the resolution
```

| Member | Returns |
|---|---|
| `InferKey()` / `InferKeys()` | The best-fitting `Key`, or every candidate ranked as `KeyMatch` |
| `RomanNumerals(key)` | Roman-numeral labels, one per chord |
| `Functions(key)` | The `HarmonicFunction` of each chord: tonic, predominant, dominant or chromatic |
| `Cadences(key)` | Each `CadenceInstance` found (authentic, plagal, half or deceptive) |
| `ChromaticChords(key)` | Each `ChromaticAnalysis`: secondary dominants, borrowed chords, Neapolitan and augmented sixths |

### Structure: sections, arrangements and form

Harmony nests inside structure. A `Section` is a typed, optionally labelled `Progression` (`SectionType.Verse`, `Chorus`, `Bridge`, ...). An `Arrangement` is a key plus an ordered list of sections. Its `Form` letters the sections by structure and names well-known patterns:

```csharp
// verse and bridge are eight-bar Progressions, parsed as above.
Arrangement song = Arrangement.Create(key,
[
    Section.Create(SectionType.Verse,  verse,  "Verse 1"),
    Section.Create(SectionType.Verse,  verse,  "Verse 2"),
    Section.Create(SectionType.Bridge, bridge, "Bridge"),
    Section.Create(SectionType.Verse,  verse,  "Verse 3"),
]);
Form form = song.Form; // Pattern "AABA", Name NamedForm.ThirtyTwoBarAABA (four eight-bar sections)
```

`Section`, `Arrangement` and `Form` all round-trip through `Parse` / `TryParse` and `ToString`.

## Semantic color

`ktsu.Semantics.Color` provides a `Color` that stores linear RGBA, so mixing, interpolation and luminance are physically correct. Perceptual work happens in Oklab, and conversions cover sRGB, Oklab, Oklch, HSL and HSV.

```csharp
using ktsu.Semantics.Color;

Color text = Color.FromHex("#777777");
Color background = NamedColors.White;

if (text.AccessibilityLevelAgainst(background) < AccessibilityLevel.AA)
{
    text = text.AdjustForContrast(background, AccessibilityLevel.AA);
}

IReadOnlyList<Color> ramp = NamedColors.Red.Gradient(NamedColors.Blue, 5); // Oklab gradient
```

| Capability | Members |
|---|---|
| Construction and conversion | `FromLinear`, `FromSrgb`, `FromBytes`, `FromHex`, `FromOklab` / `FromOklch` / `FromHsl` / `FromHsv`, and the matching `To...` methods |
| Accessibility | `RelativeLuminance`, `ContrastRatio`, `AccessibilityLevelAgainst`, `AdjustForContrast` |
| Perceptual operations | `DistanceTo`, `MixOklab`, `Gradient` |
| Linear operations | `Lerp`, `CompositeOver` |
| Color vision | `Simulate(deficiency, severity)` previews a color as seen with a color vision deficiency |

## Validation system

Validation is attribute-driven and pipes through a strategy + rule architecture:

1. **Attribute layer** — declarative validation on a type (`[IsEmailAddress]`, `[HasNonWhitespaceContent]`).
2. **Strategy layer** — `ValidateAllStrategy` (default), `ValidateAnyStrategy`, or a custom `IValidationStrategy`.
3. **Rule layer** — `IValidationRule` implementations selected per attribute.
4. **Factory layer** — `ValidationStrategyFactory` resolves the right strategy.

```csharp
// Default: all must pass
[HasNonWhitespaceContent, IsEmailAddress, EndsWith(".com")]
public sealed record BusinessEmail : SemanticString<BusinessEmail> { }

// Any can pass
[ValidateAny]
[IsEmailAddress, StartsWith("https://")]
public sealed record ContactMethod : SemanticString<ContactMethod> { }
```

The full attribute list is in `validation-reference.md`. The runtime architecture (interfaces, strategies, contracts) is in `architecture.md`.

## Performance utilities

The library is tuned for throughput-sensitive scenarios:

- `PooledStringBuilder` — pooled, disposable `StringBuilder` for hot paths.
- `InternedPathStrings` — intern frequently-used path literals.
- `SpanPathUtilities` — span-based path manipulation with no allocations.
- Validation runs once at construction and caches the verdict on the immutable record.

## Integration

### ASP.NET Core model binding

```csharp
[HttpPost]
public IActionResult CreateUser([FromBody] CreateUserRequest req)
{
    if (!EmailAddress.TryCreate(req.Email, out var email))
        return BadRequest("Invalid email");
    return Ok(new User(email));
}
```

### Entity Framework Core value conversion

```csharp
modelBuilder.Entity<User>()
    .Property(u => u.Email)
    .HasConversion(
        email => email.ToString(),
        value => EmailAddress.Create(value));
```

### Dependency injection

```csharp
services.AddTransient<ISemanticStringFactory<EmailAddress>, SemanticStringFactory<EmailAddress>>();
```

## Where to go next

- `strategy-unified-vector-quantities.md` for the physics architecture rationale and the full type hierarchy.
- `physics-generator.md` for the metadata schema and how to add new dimensions.
- `architecture.md` for SOLID/DRY patterns inside strings, paths, and validation.
- `validation-reference.md` for the complete attribute catalogue.
- `advanced-usage.md` for custom validation, contract validation, and DI patterns.
- The [Identifiers](../Semantics.Strings.Identifiers/README.md), [Music](../Semantics.Music/README.md) and [Color](../Semantics.Color/README.md) package READMEs for their full API reference.
