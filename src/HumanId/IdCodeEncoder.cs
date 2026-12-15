using System.IO.Hashing;
using System.Text;

namespace HumanId;

/// <summary>
/// Deterministically converts numeric database primary keys into fixed-length,
/// uppercase ASCII string codes with zero collisions and zero extra heap allocations,
/// and decodes those codes back into the original keys.
/// </summary>
public sealed class IdCodeEncoder
{
    private const string StandardAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"; // Base 26
    private const string SafeAlphabet = "BCDFGHJKLMNPQRSTVWXZ";         // Base 20 (No vowels or Y)

    // Fixed secondary odd primes for two-round avalanche bit-mixing
    private const uint SecondMult16 = 40_507u;
    private const uint SecondMult32 = 1_580_030_173u;
    private const ulong SecondMult64 = 11_400_714_819_323_198_485ul;

    // Multiplicative inverses of the fixed primes, used to undo the mixing when decoding.
    // An inverse modulo 2^32 (or 2^64) is also an inverse modulo every smaller power of two.
    private static readonly uint SecondInv16 = Inverse(SecondMult16);
    private static readonly uint SecondInv32 = Inverse(SecondMult32);
    private static readonly ulong SecondInv64 = Inverse(SecondMult64);

    private readonly string? _prefix;
    private readonly string _separator;

    private readonly uint _mult16;
    private readonly uint _inv16;
    private readonly uint _xor16;
    private readonly uint _mult32;
    private readonly uint _inv32;
    private readonly uint _xor32;
    private readonly ulong _mult64;
    private readonly ulong _inv64;
    private readonly ulong _xor64;
    private readonly bool _checkLetter;

    /// <summary>
    /// Gets the optional prefix prepended to generated codes, or <see langword="null"/> if none is configured.
    /// </summary>
    public string? Prefix => _prefix;

    /// <summary>
    /// Gets the delimiter placed between the prefix and the encoded body.
    /// </summary>
    public string Separator => _separator;

    /// <summary>
    /// Gets whether codes end with a check letter that lets decoding reject typos.
    /// </summary>
    public bool CheckLetter => _checkLetter;

    /// <summary>
    /// Initializes a deterministic, collision-free ID encoder for a specific domain or database table.
    /// </summary>
    /// <param name="seed">Unique seed (such as a table name like <c>"Users"</c>) to isolate sequences.</param>
    /// <param name="prefix">Optional prefix prepended to generated codes (such as <c>"USR"</c>).</param>
    /// <param name="separator">Delimiter placed between <paramref name="prefix"/> and the code body (defaults to <c>"-"</c>).</param>
    /// <param name="checkLetter">
    /// When <see langword="true"/> (the default), each code ends with one extra check letter, and decoding rejects
    /// any code with a single wrong letter or two neighbouring letters swapped.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="seed"/> is null or empty.</exception>
    public IdCodeEncoder(string seed, string? prefix = null, string separator = "-", bool checkLetter = true)
    {
        ArgumentException.ThrowIfNullOrEmpty(seed);

        _prefix = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim();
        _separator = separator ?? string.Empty;
        _checkLetter = checkLetter;

        byte[] bytes = Encoding.UTF8.GetBytes(seed);

        // Derive two independent 64-bit hashes from the seed
        ulong h1 = XxHash64.HashToUInt64(bytes, seed: 0x1234_5678_9ABC_DEF0L);
        ulong h2 = XxHash64.HashToUInt64(bytes, seed: unchecked((long)0x9E37_79B9_7F4A_7C15UL));

        // Force odd multipliers (LSB = 1) to guarantee bijective 1-to-1 mappings modulo 2^n
        _mult64 = h1 | 1ul;
        _xor64 = h2;

        _mult32 = (uint)h1 | 1u;
        _xor32 = (uint)h2;

        _mult16 = ((uint)(h1 >> 32) & 0xFFFFu) | 1u;
        _xor16 = ((uint)(h2 >> 32) & 0xFFFFu);

        _inv16 = Inverse(_mult16);
        _inv32 = Inverse(_mult32);
        _inv64 = Inverse(_mult64);
    }

    /// <summary>
    /// Initializes a deterministic, collision-free ID encoder from <see cref="IdCodeEncoderOptions"/>.
    /// </summary>
    /// <param name="options">Configuration options specifying the seed, prefix, separator, and check letter.</param>
    public IdCodeEncoder(IdCodeEncoderOptions options)
        : this(
            (options ?? throw new ArgumentNullException(nameof(options))).Seed,
            options.Prefix,
            options.Separator,
            options.CheckLetter)
    {
    }

    /// <summary>
    /// Encodes a 16-bit unsigned ID (0 to 65,535). Code body length (before the check letter, if any) is 4 characters.
    /// </summary>
    public string Encode16(ushort id, bool profanitySafe = false, bool scramble = true)
    {
        uint val = id;
        if (scramble)
        {
            val = ((val * _mult16) ^ _xor16) & 0xFFFFu;
            val = ((val * SecondMult16) ^ (_xor16 >> 3)) & 0xFFFFu;
        }
        return FormatCode(val, codeLength: 4, profanitySafe);
    }

    /// <summary>
    /// Encodes a non-negative 31-bit signed ID (0 to 2,147,483,647).
    /// Code body length (before the check letter, if any) is 7 characters (or 8 when <paramref name="profanitySafe"/> is <see langword="true"/>).
    /// </summary>
    public string Encode31(int id, bool profanitySafe = false, bool scramble = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);

        uint val = (uint)id;
        if (scramble)
        {
            val = ((val * _mult32) ^ _xor32) & 0x7FFF_FFFFu;
            val = ((val * SecondMult32) ^ (_xor32 >> 5)) & 0x7FFF_FFFFu;
        }
        return FormatCode(val, codeLength: profanitySafe ? 8 : 7, profanitySafe);
    }

    /// <summary>
    /// Encodes a 32-bit unsigned ID (0 to 4,294,967,295).
    /// Code body length (before the check letter, if any) is 7 characters (or 8 when <paramref name="profanitySafe"/> is <see langword="true"/>).
    /// </summary>
    public string Encode32(uint id, bool profanitySafe = false, bool scramble = true)
    {
        uint val = id;
        if (scramble)
        {
            val = unchecked((val * _mult32) ^ _xor32);
            val = unchecked((val * SecondMult32) ^ (_xor32 >> 5));
        }
        return FormatCode(val, codeLength: profanitySafe ? 8 : 7, profanitySafe);
    }

    /// <summary>
    /// Encodes a non-negative 63-bit signed ID (0 to 9,223,372,036,854,775,807).
    /// Code body length (before the check letter, if any) is 14 characters (or 15 when <paramref name="profanitySafe"/> is <see langword="true"/>).
    /// </summary>
    public string Encode63(long id, bool profanitySafe = false, bool scramble = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);

        ulong val = (ulong)id;
        if (scramble)
        {
            val = ((val * _mult64) ^ _xor64) & 0x7FFF_FFFF_FFFF_FFFFul;
            val = ((val * SecondMult64) ^ (_xor64 >> 7)) & 0x7FFF_FFFF_FFFF_FFFFul;
        }
        return FormatCode(val, codeLength: profanitySafe ? 15 : 14, profanitySafe);
    }

    /// <summary>
    /// Encodes a 64-bit unsigned ID (0 to 18,446,744,073,709,551,615).
    /// Code body length (before the check letter, if any) is 14 characters (or 15 when <paramref name="profanitySafe"/> is <see langword="true"/>).
    /// </summary>
    public string Encode64(ulong id, bool profanitySafe = false, bool scramble = true)
    {
        ulong val = id;
        if (scramble)
        {
            val = unchecked((val * _mult64) ^ _xor64);
            val = unchecked((val * SecondMult64) ^ (_xor64 >> 7));
        }
        return FormatCode(val, codeLength: profanitySafe ? 15 : 14, profanitySafe);
    }

    // Each Decode/TryDecode pair reverses the matching Encode method. Pass the same
    // profanitySafe and scramble values that produced the code: the code itself does not record them.
    // Input is trimmed and matched case-insensitively, so "usr-bcdfghj" decodes like "USR-BCDFGHJ".

    /// <summary>
    /// Decodes a code produced by <see cref="Encode16"/> with the same <paramref name="profanitySafe"/> and <paramref name="scramble"/> settings.
    /// </summary>
    /// <exception cref="FormatException">Thrown when <paramref name="code"/> is not a valid 16-bit code for this encoder.</exception>
    public ushort Decode16(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)
        => TryDecode16(code, out ushort id, profanitySafe, scramble) ? id : throw InvalidCode(code);

    /// <summary>
    /// Attempts to decode a code produced by <see cref="Encode16"/>.
    /// Returns <see langword="false"/> when the code has the wrong prefix, length or characters, or is out of range.
    /// </summary>
    public bool TryDecode16(ReadOnlySpan<char> code, out ushort id, bool profanitySafe = false, bool scramble = true)
    {
        id = 0;
        if (!TryParseBody(code, codeLength: 4, profanitySafe, out ulong raw) || raw > 0xFFFFu)
        {
            return false;
        }

        uint val = (uint)raw;
        if (scramble)
        {
            val = unchecked((val ^ (_xor16 >> 3)) * SecondInv16) & 0xFFFFu;
            val = unchecked((val ^ _xor16) * _inv16) & 0xFFFFu;
        }
        id = (ushort)val;
        return true;
    }

    /// <summary>
    /// Decodes a code produced by <see cref="Encode31"/> with the same <paramref name="profanitySafe"/> and <paramref name="scramble"/> settings.
    /// </summary>
    /// <exception cref="FormatException">Thrown when <paramref name="code"/> is not a valid 31-bit code for this encoder.</exception>
    public int Decode31(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)
        => TryDecode31(code, out int id, profanitySafe, scramble) ? id : throw InvalidCode(code);

    /// <summary>
    /// Attempts to decode a code produced by <see cref="Encode31"/>.
    /// Returns <see langword="false"/> when the code has the wrong prefix, length or characters, or is out of range.
    /// </summary>
    public bool TryDecode31(ReadOnlySpan<char> code, out int id, bool profanitySafe = false, bool scramble = true)
    {
        id = 0;
        if (!TryParseBody(code, codeLength: profanitySafe ? 8 : 7, profanitySafe, out ulong raw) || raw > 0x7FFF_FFFFu)
        {
            return false;
        }

        uint val = (uint)raw;
        if (scramble)
        {
            val = unchecked((val ^ (_xor32 >> 5)) * SecondInv32) & 0x7FFF_FFFFu;
            val = unchecked((val ^ _xor32) * _inv32) & 0x7FFF_FFFFu;
        }
        id = (int)val;
        return true;
    }

    /// <summary>
    /// Decodes a code produced by <see cref="Encode32"/> with the same <paramref name="profanitySafe"/> and <paramref name="scramble"/> settings.
    /// </summary>
    /// <exception cref="FormatException">Thrown when <paramref name="code"/> is not a valid 32-bit code for this encoder.</exception>
    public uint Decode32(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)
        => TryDecode32(code, out uint id, profanitySafe, scramble) ? id : throw InvalidCode(code);

    /// <summary>
    /// Attempts to decode a code produced by <see cref="Encode32"/>.
    /// Returns <see langword="false"/> when the code has the wrong prefix, length or characters, or is out of range.
    /// </summary>
    public bool TryDecode32(ReadOnlySpan<char> code, out uint id, bool profanitySafe = false, bool scramble = true)
    {
        id = 0;
        if (!TryParseBody(code, codeLength: profanitySafe ? 8 : 7, profanitySafe, out ulong raw) || raw > uint.MaxValue)
        {
            return false;
        }

        uint val = (uint)raw;
        if (scramble)
        {
            val = unchecked((val ^ (_xor32 >> 5)) * SecondInv32);
            val = unchecked((val ^ _xor32) * _inv32);
        }
        id = val;
        return true;
    }

    /// <summary>
    /// Decodes a code produced by <see cref="Encode63"/> with the same <paramref name="profanitySafe"/> and <paramref name="scramble"/> settings.
    /// </summary>
    /// <exception cref="FormatException">Thrown when <paramref name="code"/> is not a valid 63-bit code for this encoder.</exception>
    public long Decode63(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)
        => TryDecode63(code, out long id, profanitySafe, scramble) ? id : throw InvalidCode(code);

    /// <summary>
    /// Attempts to decode a code produced by <see cref="Encode63"/>.
    /// Returns <see langword="false"/> when the code has the wrong prefix, length or characters, or is out of range.
    /// </summary>
    public bool TryDecode63(ReadOnlySpan<char> code, out long id, bool profanitySafe = false, bool scramble = true)
    {
        id = 0;
        if (!TryParseBody(code, codeLength: profanitySafe ? 15 : 14, profanitySafe, out ulong val) || val > long.MaxValue)
        {
            return false;
        }

        if (scramble)
        {
            val = unchecked((val ^ (_xor64 >> 7)) * SecondInv64) & 0x7FFF_FFFF_FFFF_FFFFul;
            val = unchecked((val ^ _xor64) * _inv64) & 0x7FFF_FFFF_FFFF_FFFFul;
        }
        id = (long)val;
        return true;
    }

    /// <summary>
    /// Decodes a code produced by <see cref="Encode64"/> with the same <paramref name="profanitySafe"/> and <paramref name="scramble"/> settings.
    /// </summary>
    /// <exception cref="FormatException">Thrown when <paramref name="code"/> is not a valid 64-bit code for this encoder.</exception>
    public ulong Decode64(ReadOnlySpan<char> code, bool profanitySafe = false, bool scramble = true)
        => TryDecode64(code, out ulong id, profanitySafe, scramble) ? id : throw InvalidCode(code);

    /// <summary>
    /// Attempts to decode a code produced by <see cref="Encode64"/>.
    /// Returns <see langword="false"/> when the code has the wrong prefix, length or characters, or is out of range.
    /// </summary>
    public bool TryDecode64(ReadOnlySpan<char> code, out ulong id, bool profanitySafe = false, bool scramble = true)
    {
        id = 0;
        if (!TryParseBody(code, codeLength: profanitySafe ? 15 : 14, profanitySafe, out ulong val))
        {
            return false;
        }

        if (scramble)
        {
            val = unchecked((val ^ (_xor64 >> 7)) * SecondInv64);
            val = unchecked((val ^ _xor64) * _inv64);
        }
        id = val;
        return true;
    }

    // Strips and checks the prefix, reads the fixed-length body as a base-26 or base-20 number, and
    // verifies the check letter when the encoder uses one. Fails on a wrong length, a wrong prefix,
    // a character outside the alphabet, a value above ulong.MaxValue, or a check letter that does not match.
    private bool TryParseBody(ReadOnlySpan<char> code, int codeLength, bool profanitySafe, out ulong value)
    {
        value = 0;
        code = code.Trim();
        int letters = codeLength + (_checkLetter ? 1 : 0);

        if (_prefix is not null)
        {
            int prefixOffset = _prefix.Length + _separator.Length;
            if (code.Length != prefixOffset + letters
                || !code[.._prefix.Length].Equals(_prefix, StringComparison.OrdinalIgnoreCase)
                || !code.Slice(_prefix.Length, _separator.Length).Equals(_separator, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            code = code[prefixOffset..];
        }
        else if (code.Length != letters)
        {
            return false;
        }

        ReadOnlySpan<char> body = code[..codeLength];
        ulong radix = profanitySafe ? 20ul : 26ul;
        foreach (char c in body)
        {
            int digit = DigitValue(c, profanitySafe);
            if (digit < 0 || value > (ulong.MaxValue - (ulong)digit) / radix)
            {
                return false;
            }
            value = (value * radix) + (ulong)digit;
        }

        if (_checkLetter && DigitValue(code[codeLength], profanitySafe) != CheckDigit(body, profanitySafe))
        {
            value = 0;
            return false;
        }
        return true;
    }

    // Check letter (Verhoeff's method). The N letters of the alphabet (N = 26, or 20 when profanity-safe)
    // are numbered 0..N-1 and treated as the elements of the dihedral group of order N: number k < N/2 is
    // the rotation r^k and number k >= N/2 is the reflection s·r^(k - N/2). The check letter c makes
    //     σ^L(d0) · σ^(L-1)(d1) · … · σ(d(L-1)) · c = identity
    // for body digits d0..d(L-1), where σ is a fixed permutation with σ(u)·v ≠ σ(v)·u whenever u ≠ v.
    // Cancellation in the group catches every single wrong letter; that property of σ catches every swap
    // of two neighbouring letters, including a swap of the last body letter with the check letter.
    private static int CheckDigit(ReadOnlySpan<char> body, bool profanitySafe)
    {
        ReadOnlySpan<byte> sigma = profanitySafe ? Sigma20 : Sigma26;
        int half = sigma.Length / 2;
        int product = 0; // identity

        for (int j = 0; j < body.Length; j++)
        {
            int x = DigitValue(body[j], profanitySafe);
            for (int power = body.Length - j; power > 0; power--)
            {
                x = sigma[x];
            }
            product = DihedralMultiply(product, x, half);
        }
        return DihedralInverse(product, half);
    }

    // Permutations σ for the dihedral groups of order 26 and 20, found by a backtracking search.
    // The tests check σ(u)·v ≠ σ(v)·u for every pair u ≠ v.
    private static ReadOnlySpan<byte> Sigma26 =>
        [0, 2, 1, 5, 7, 3, 10, 4, 13, 15, 6, 14, 16, 8, 9, 11, 12, 18, 19, 20, 23, 17, 25, 21, 22, 24];

    private static ReadOnlySpan<byte> Sigma20 =>
        [0, 2, 1, 5, 7, 3, 10, 4, 11, 14, 6, 9, 13, 8, 18, 16, 17, 12, 19, 15];

    // r^i·r^j = r^(i+j);  r^i·s r^j = s r^(j-i);  s r^i·r^j = s r^(i+j);  s r^i·s r^j = r^(j-i)  (exponents mod n)
    internal static int DihedralMultiply(int a, int b, int n)
    {
        bool aReflects = a >= n;
        bool bReflects = b >= n;
        int i = aReflects ? a - n : a;
        int j = bReflects ? b - n : b;

        if (!bReflects)
        {
            int sum = i + j >= n ? i + j - n : i + j;
            return aReflects ? n + sum : sum;
        }

        int difference = j - i < 0 ? j - i + n : j - i;
        return aReflects ? difference : n + difference;
    }

    // A rotation r^i inverts to r^(n-i); every reflection is its own inverse.
    private static int DihedralInverse(int a, int n) => a >= n ? a : (n - a) % n;

    // Exposed to the tests so they can verify the anti-symmetry property of σ.
    internal static ReadOnlySpan<byte> SigmaFor(bool profanitySafe) => profanitySafe ? Sigma20 : Sigma26;

    // Maps a letter (either case) to its digit value, or -1 when it is not in the alphabet.
    private static int DigitValue(char c, bool profanitySafe)
    {
        // OR-ing 0x20 folds ASCII upper case onto lower case; anything else lands outside 'a'..'z'.
        int letter = (c | 0x20) - 'a';
        if ((uint)letter >= 26u)
        {
            return -1;
        }
        return profanitySafe ? SafeDigits[letter] : letter;
    }

    // Digit value of each letter a..z in SafeAlphabet ("BCDFGHJKLMNPQRSTVWXZ"); -1 for vowels and Y.
    private static ReadOnlySpan<sbyte> SafeDigits =>
    [
        -1, 0, 1, 2, -1, 3, 4, 5, -1, 6, 7, 8, 9,       // a..m
        10, -1, 11, 12, 13, 14, 15, -1, 16, 17, 18, -1, 19 // n..z
    ];

    private static FormatException InvalidCode(ReadOnlySpan<char> code)
        => new($"'{code}' is not a valid code for this encoder and settings.");

    // Newton's iteration for the inverse of an odd number modulo 2^32: each step doubles the
    // number of correct low bits, starting from 3 (any odd m satisfies m * m ≡ 1 mod 8).
    private static uint Inverse(uint m)
    {
        uint inv = m;
        for (int i = 0; i < 4; i++)
        {
            inv = unchecked(inv * (2u - (m * inv)));
        }
        return inv;
    }

    // Same as above modulo 2^64: five steps take 3 correct bits to 96.
    private static ulong Inverse(ulong m)
    {
        ulong inv = m;
        for (int i = 0; i < 5; i++)
        {
            inv = unchecked(inv * (2ul - (m * inv)));
        }
        return inv;
    }

    private string FormatCode(ulong value, int codeLength, bool profanitySafe)
    {
        int prefixOffset = _prefix is null ? 0 : _prefix.Length + _separator.Length;
        int totalLength = prefixOffset + codeLength + (_checkLetter ? 1 : 0);

        return string.Create(
            totalLength,
            (value, profanitySafe, _checkLetter, _prefix, _separator, prefixOffset, codeLength),
            static (span, state) =>
            {
                if (state._prefix is not null)
                {
                    state._prefix.AsSpan().CopyTo(span);
                    state._separator.AsSpan().CopyTo(span.Slice(state._prefix.Length));
                }

                ulong v = state.value;
                string chars = state.profanitySafe ? SafeAlphabet : StandardAlphabet;
                ulong baseLen = (ulong)chars.Length;
                Span<char> body = span.Slice(state.prefixOffset, state.codeLength);

                for (int i = body.Length - 1; i >= 0; i--)
                {
                    body[i] = chars[(int)(v % baseLen)];
                    v /= baseLen;
                }

                if (state._checkLetter)
                {
                    span[^1] = chars[CheckDigit(body, state.profanitySafe)];
                }
            });
    }
}
