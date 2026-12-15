# HumanId (.NET 11 / C# 15)

A fast, Native AOT-compatible, zero-extra-allocation C# library that turns numeric database primary keys (`ushort`, `int`, `uint`, `long`, `ulong`) into short, fixed-length, human-readable letter codes, and turns those codes back into the original keys. Codes are easy to read aloud, type, print on a document or search for.

```bash
dotnet add package HumanId
```

## Features

- **Bidirectional:** Every `EncodeNN` method has a matching `DecodeNN` (throws `FormatException`) and `TryDecodeNN` (returns `false`). Decoding ignores case and surrounding whitespace, checks the prefix, and rejects codes of the wrong length, with characters outside the alphabet, or out of range for the width.
- **Check Letter (on by default):** Each code ends with one extra letter computed with Verhoeff's method over a dihedral group. Decoding rejects every code with a single wrong letter or two neighbouring letters swapped, the most common mistakes people make copying a code. Turn it off with `checkLetter: false`.
- **Zero Collisions (1-to-1 Bijection):** Uses two-round odd modular multiplication and XOR bit-mixing within each bit boundary (2¹⁶, 2³¹, 2³², 2⁶³, 2⁶⁴).
- **Seeded Domain Isolation:** Derives independent scrambling constants from a domain seed via `XxHash64`, so identical numeric primary keys produce unrelated codes across tables.
- **Dependency Injection Ready:** Includes `AddIdCodeEncoder`, `AddKeyedIdCodeEncoder` (.NET Keyed Services), and `IIdCodeEncoderFactory` extensions.
- **Built-In Profanity Safety:** Optional 20-character consonant-only alphabet (`BCDFGHJKLMNPQRSTVWXZ`) eliminates vowels and `Y` to prevent accidental English words without maintaining blocklists.
- **Single-Allocation Formatting:** Uses `string.Create` and `Span<char>` to write prefixes, separators, and encoded digits directly into the final string buffer.

## Code Length Matrix

| Method | Input Type | Max Value | Standard (`A–Z`, Base 26) | Profanity-Safe (Base 20) |
| :--- | :--- | :--- | :--- | :--- |
| `Encode16` | `ushort` | 65,535 | **4 chars** | **4 chars** |
| `Encode31` | `int` (≥ 0) | 2,147,483,647 | **7 chars** | **8 chars** |
| `Encode32` | `uint` | 4,294,967,295 | **7 chars** | **8 chars** |
| `Encode63` | `long` (≥ 0) | 9,223,372,036,854,775,807 | **14 chars** | **15 chars** |
| `Encode64` | `ulong` | 18,446,744,073,709,551,615 | **14 chars** | **15 chars** |

Lengths are for the code body. The check letter adds one more, so a 16-bit code is 5 letters (for example `BQJEI`), plus any prefix and separator.

## Quickstart

### 1. Register in Dependency Injection

```csharp
using Microsoft.Extensions.DependencyInjection;
using HumanId;

var services = new ServiceCollection();

services.AddKeyedIdCodeEncoder("Users", seed: "Users-v1", prefix: "USR");
services.AddKeyedIdCodeEncoder("Orders", seed: "Orders-v1", prefix: "ORD");
```

### 2. Inject and Encode

```csharp
public sealed class UserController(
    [FromKeyedServices("Users")] IdCodeEncoder userEncoder)
{
    public string GetPublicId(int databaseId)
        => userEncoder.Encode31(databaseId, profanitySafe: true);
}
```

### 3. Decode

```csharp
int id = userEncoder.Decode31("USR-BFCPBFXSW", profanitySafe: true);

if (userEncoder.TryDecode31(typedByAPerson, out int userId, profanitySafe: true))
{
    // found the record
}
```

Decode with the same encoder settings (seed, prefix, separator) and the same `profanitySafe` and `scramble` values that produced the code: the code itself does not record them.

## Limitations

- **Not encryption.** Scrambling hides the order of your IDs from casual readers, but anyone with the seed, or enough known ID–code pairs, can work out the mapping. Do not use codes as access control.
- **Typo detection has limits.** The check letter catches any single wrong letter and any swap of two neighbouring letters. Rarer mistakes (two wrong letters, or a swap of letters further apart) are still caught at least 25 times in 26 (19 in 20 when profanity-safe), so the rest decode to a different, valid ID. With the check letter off, nearly every mistyped code decodes to some ID.

## Solution Layout

- `src/HumanId` — Core library (`net11.0`, C# 15, Native AOT compatible) + DI extensions.
- `samples/HumanId.Sample` — Runnable console demonstration.
- `tests/HumanId.Tests` — xUnit test suite including exhaustive 16-bit collision and round-trip verification.
- `benchmarks/HumanId.Benchmarks` — BenchmarkDotNet memory and throughput benchmarks.
- `docs/` — [Architecture](https://github.com/xriskbooks/HumanId/blob/main/docs/ARCHITECTURE.md) and [API Reference](https://github.com/xriskbooks/HumanId/blob/main/docs/API_REFERENCE.md).

## Running Tests & Benchmarks

```bash
dotnet test
dotnet run --project samples/HumanId.Sample
dotnet run -c Release --project benchmarks/HumanId.Benchmarks
```

## License

MIT © X-Risk Books, LLC. See [LICENSE](https://github.com/xriskbooks/HumanId/blob/main/LICENSE) and the [changelog](https://github.com/xriskbooks/HumanId/blob/main/CHANGELOG.md).
