# Changelog

All notable changes to the HumanId package are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## Unreleased

## 1.0.0 - 2026-12-15

First release.

### Added

- `IdCodeEncoder` turns 16-, 31-, 32-, 63- and 64-bit IDs into short letter codes (`Encode16` through `Encode64`). Codes are deterministic and collision-free, scrambled per seed so that neighbouring IDs look unrelated, with an optional prefix and a profanity-safe 20-letter alphabet.
- Decoding: `Decode16`/`TryDecode16` through `Decode64`/`TryDecode64` turn a code back into its ID. Decoding ignores case and surrounding whitespace, checks the prefix, and rejects codes of the wrong length, with characters outside the alphabet, or out of range for the width.
- Check letter, on by default: every code ends with one extra letter, and decoding rejects any code with a single wrong letter or two neighbouring letters swapped. Turn it off with `checkLetter: false` (constructor and DI methods) or `IdCodeEncoderOptions.CheckLetter = false`.
- Dependency injection: `AddIdCodeEncoder`, `AddKeyedIdCodeEncoder` and `IIdCodeEncoderFactory` for one encoder per table.
