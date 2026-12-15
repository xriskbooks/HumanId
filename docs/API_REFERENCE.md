# API Reference

## `HumanId.IdCodeEncoder`

### Constructors
- `IdCodeEncoder(string seed, string? prefix = null, string separator = "-", bool checkLetter = true)`
- `IdCodeEncoder(IdCodeEncoderOptions options)`

### Properties
- `string? Prefix { get; }` — Trimmed prefix string, or `null`.
- `string Separator { get; }` — Separator string between prefix and code body.
- `bool CheckLetter { get; }` — Whether codes end with a check letter. When `true`, every code is one letter longer and decoding rejects any single wrong letter or swap of neighbouring letters.

### Encoding Methods
- `string Encode16(ushort id, bool profanitySafe = false, bool scramble = true)`
- `string Encode31(int id, bool profanitySafe = false, bool scramble = true)` — Throws `ArgumentOutOfRangeException` if `id < 0`.
- `string Encode32(uint id, bool profanitySafe = false, bool scramble = true)`
- `string Encode63(long id, bool profanitySafe = false, bool scramble = true)` — Throws `ArgumentOutOfRangeException` if `id < 0`.
- `string Encode64(ulong id, bool profanitySafe = false, bool scramble = true)`

### Decoding Methods

Each width has a pair. `DecodeNN` throws `FormatException` for an invalid code; `TryDecodeNN` returns `false` and sets `id` to `0`. Pass the same `profanitySafe` and `scramble` values used to encode. Input is trimmed and matched case-insensitively; the prefix and separator, when configured, must be present, and so must the check letter when `CheckLetter` is `true`.

- `ushort Decode16(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)`
- `bool TryDecode16(ReadOnlySpan<char> code, out ushort id, bool profanitySafe = false, bool scramble = true)`
- `int Decode31(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)`
- `bool TryDecode31(ReadOnlySpan<char> code, out int id, bool profanitySafe = false, bool scramble = true)`
- `uint Decode32(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)`
- `bool TryDecode32(ReadOnlySpan<char> code, out uint id, bool profanitySafe = false, bool scramble = true)`
- `long Decode63(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)`
- `bool TryDecode63(ReadOnlySpan<char> code, out long id, bool profanitySafe = false, bool scramble = true)`
- `ulong Decode64(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)`
- `bool TryDecode64(ReadOnlySpan<char> code, out ulong id, bool profanitySafe = false, bool scramble = true)`

A code is rejected when its length or prefix is wrong, when it holds a character outside the alphabet (A–Z, or `BCDFGHJKLMNPQRSTVWXZ` in profanity-safe mode), when its value is out of range for the width, or when its check letter does not match.

## `HumanId.IdCodeEncoderOptions`

- `string Seed` — Seed that derives the scrambling constants.
- `string? Prefix` — Optional prefix.
- `string Separator` — Separator between prefix and code body (default `"-"`).
- `bool CheckLetter` — Whether codes end with a check letter (default `true`).

## `HumanId.ServiceCollectionExtensions`

- `AddIdCodeEncoder(this IServiceCollection services, string seed, string? prefix = null, string separator = "-", bool checkLetter = true)` — Registers a default singleton `IdCodeEncoder`.
- `AddKeyedIdCodeEncoder(this IServiceCollection services, string name, string seed, string? prefix = null, string separator = "-", bool checkLetter = true)` — Registers a named keyed singleton `IdCodeEncoder` and wires `IIdCodeEncoderFactory`.
- `AddKeyedIdCodeEncoder(this IServiceCollection services, string name, Action<IdCodeEncoderOptions> configure)` — Registers a named keyed singleton `IdCodeEncoder` via options delegate.

## `HumanId.IIdCodeEncoderFactory`

- `IdCodeEncoder GetEncoder(string name)` — Returns the named encoder or throws `KeyNotFoundException`.
- `bool TryGetEncoder(string name, out IdCodeEncoder? encoder)` — Safely looks up a named encoder.
