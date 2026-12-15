using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HumanId.Tests;

public sealed class IdCodeEncoderTests
{
    private const string VowelsAndY = "AEIOUY";
    private const string RoundTripSeed = "RoundTrip-v1";
    private const string StandardLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string SafeLetters = "BCDFGHJKLMNPQRSTVWXZ";
    private const int RandomSamples = 5_000;
    private const int RandomSeed = 20_261_214;

    [Theory]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    public void Decode16_Exhaustive_RoundTripsEveryId(bool profanitySafe, bool scramble, bool checkLetter)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed, checkLetter: checkLetter);

        for (int i = 0; i <= ushort.MaxValue; i++)
        {
            string code = encoder.Encode16((ushort)i, profanitySafe, scramble);

            Assert.Equal((ushort)i, encoder.Decode16(code, profanitySafe, scramble));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sigma_IsAntiSymmetricPermutation(bool profanitySafe)
    {
        ReadOnlySpan<byte> sigma = IdCodeEncoder.SigmaFor(profanitySafe);
        int size = profanitySafe ? SafeLetters.Length : StandardLetters.Length;
        int half = size / 2;

        Assert.Equal(size, sigma.Length);
        Assert.Equal(size, new HashSet<byte>(sigma.ToArray()).Count);
        for (int u = 0; u < size; u++)
        {
            for (int v = 0; v < size; v++)
            {
                if (u != v)
                {
                    Assert.NotEqual(
                        IdCodeEncoder.DihedralMultiply(sigma[u], v, half),
                        IdCodeEncoder.DihedralMultiply(sigma[v], u, half));
                }
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Decode16_WithCheckLetter_RejectsEverySingleWrongLetterAndNeighbourSwap(bool profanitySafe)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed, prefix: "DOC");
        string letters = profanitySafe ? SafeLetters : StandardLetters;
        int bodyStart = "DOC-".Length;

        for (int i = 0; i <= ushort.MaxValue; i++)
        {
            string code = encoder.Encode16((ushort)i, profanitySafe);
            Assert.Equal(bodyStart + 5, code.Length);

            AssertEveryTypoIsRejected(code, bodyStart, letters, typo => encoder.TryDecode16(typo, out _, profanitySafe));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Decode31_And_Decode63_WithCheckLetter_RejectEverySingleWrongLetterAndNeighbourSwap(bool profanitySafe)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed);
        var random = new Random(RandomSeed);
        string letters = profanitySafe ? SafeLetters : StandardLetters;

        for (int i = 0; i < 500; i++)
        {
            string code31 = encoder.Encode31(random.Next(), profanitySafe);
            string code63 = encoder.Encode63(random.NextInt64(), profanitySafe);

            AssertEveryTypoIsRejected(code31, 0, letters, typo => encoder.TryDecode31(typo, out _, profanitySafe));
            AssertEveryTypoIsRejected(code63, 0, letters, typo => encoder.TryDecode63(typo, out _, profanitySafe));
        }
    }

    [Fact]
    public void CheckLetter_Off_GivesBodyOnlyCodesThatACheckedEncoderRejects()
    {
        var unchecked16 = new IdCodeEncoder(RoundTripSeed, checkLetter: false);
        var checked16 = new IdCodeEncoder(RoundTripSeed);

        string code = unchecked16.Encode16(42);

        Assert.Equal(4, code.Length);
        Assert.False(unchecked16.CheckLetter);
        Assert.True(checked16.CheckLetter);
        Assert.Equal(code, checked16.Encode16(42)[..4]);
        Assert.False(checked16.TryDecode16(code, out _));
    }

    private static void AssertEveryTypoIsRejected(string code, int bodyStart, string letters, Func<string, bool> tryDecode)
    {
        char[] chars = code.ToCharArray();

        for (int position = bodyStart; position < chars.Length; position++)
        {
            char original = chars[position];
            foreach (char replacement in letters)
            {
                if (replacement == original)
                {
                    continue;
                }
                chars[position] = replacement;
                Assert.False(tryDecode(new string(chars)), $"{code}: wrong letter at {position} accepted as {new string(chars)}");
            }
            chars[position] = original;
        }

        for (int position = bodyStart; position < chars.Length - 1; position++)
        {
            if (chars[position] == chars[position + 1])
            {
                continue;
            }
            (chars[position], chars[position + 1]) = (chars[position + 1], chars[position]);
            Assert.False(tryDecode(new string(chars)), $"{code}: swap at {position} accepted as {new string(chars)}");
            (chars[position], chars[position + 1]) = (chars[position + 1], chars[position]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Decode16_EveryWellFormedCode_IsRejectedOrReencodesToItself(bool profanitySafe)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed, checkLetter: false);
        string letters = profanitySafe ? SafeLetters : StandardLetters;
        int accepted = 0;

        foreach (char a in letters)
        foreach (char b in letters)
        foreach (char c in letters)
        foreach (char d in letters)
        {
            string code = $"{a}{b}{c}{d}";
            if (encoder.TryDecode16(code, out ushort id, profanitySafe))
            {
                accepted++;
                Assert.Equal(code, encoder.Encode16(id, profanitySafe));
            }
        }

        Assert.Equal(ushort.MaxValue + 1, accepted);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void Decode31_And_Decode32_RoundTripBoundaryAndRandomIds(bool profanitySafe, bool scramble)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed);
        var random = new Random(RandomSeed);
        var ids = new List<uint> { 0u, 1u, int.MaxValue - 1u, int.MaxValue, int.MaxValue + 1u, uint.MaxValue };
        for (int i = 0; i < RandomSamples; i++)
        {
            ids.Add((uint)random.NextInt64(0, (long)uint.MaxValue + 1));
        }

        foreach (uint id in ids)
        {
            if (id <= int.MaxValue)
            {
                string code31 = encoder.Encode31((int)id, profanitySafe, scramble);
                Assert.Equal((int)id, encoder.Decode31(code31, profanitySafe, scramble));
            }

            string code32 = encoder.Encode32(id, profanitySafe, scramble);
            Assert.Equal(id, encoder.Decode32(code32, profanitySafe, scramble));
        }
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void Decode63_And_Decode64_RoundTripBoundaryAndRandomIds(bool profanitySafe, bool scramble)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed);
        var random = new Random(RandomSeed);
        var ids = new List<ulong> { 0ul, 1ul, long.MaxValue - 1ul, long.MaxValue, long.MaxValue + 1ul, ulong.MaxValue };
        for (int i = 0; i < RandomSamples; i++)
        {
            ids.Add(unchecked((ulong)random.NextInt64(long.MinValue, long.MaxValue)));
        }

        foreach (ulong id in ids)
        {
            if (id <= long.MaxValue)
            {
                string code63 = encoder.Encode63((long)id, profanitySafe, scramble);
                Assert.Equal((long)id, encoder.Decode63(code63, profanitySafe, scramble));
            }

            string code64 = encoder.Encode64(id, profanitySafe, scramble);
            Assert.Equal(id, encoder.Decode64(code64, profanitySafe, scramble));
        }
    }

    [Fact]
    public void Decode_WithPrefix_RoundTripsAndIgnoresCaseAndSurroundingWhitespace()
    {
        var encoder = new IdCodeEncoder("Contracts-v1", prefix: "DOC");
        string code = encoder.Encode31(123_456, profanitySafe: true);

        int exact = encoder.Decode31(code, profanitySafe: true);
        int relaxed = encoder.Decode31($"  {code.ToLowerInvariant()}\t", profanitySafe: true);

        Assert.Equal(123_456, exact);
        Assert.Equal(123_456, relaxed);
    }

    [Fact]
    public void TryDecode_RejectsMissingOrWrongPrefix()
    {
        var documents = new IdCodeEncoder("Contracts-v1", prefix: "DOC");
        var orders = new IdCodeEncoder("Contracts-v1", prefix: "ORD");
        string code = documents.Encode31(42);
        string body = code["DOC-".Length..];

        Assert.False(documents.TryDecode31(body, out _));
        Assert.False(orders.TryDecode31(code, out _));
        Assert.False(documents.TryDecode31("DOC_" + body, out _));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("ABCDEF", false)]
    [InlineData("ABCDEFGH", false)]
    [InlineData("ABC1EFG", false)]
    [InlineData("ABC-EFG", false)]
    [InlineData("ÄBCDEFG", false)]
    [InlineData("ZZZZZZZ", false)]
    [InlineData("BCDFGHJ", true)]
    [InlineData("BCDFGHJA", true)]
    [InlineData("BCDFGHJY", true)]
    public void TryDecode31_RejectsMalformedOrOutOfRangeCodes(string code, bool profanitySafe)
    {
        var encoder = new IdCodeEncoder(RoundTripSeed, checkLetter: false);

        bool decoded = encoder.TryDecode31(code, out int id, profanitySafe);

        Assert.False(decoded);
        Assert.Equal(0, id);
    }

    [Fact]
    public void TryDecode_RejectsValuesAboveEachWidth()
    {
        var encoder = new IdCodeEncoder(RoundTripSeed, checkLetter: false);

        Assert.False(encoder.TryDecode16("ZZZZ", out _));
        Assert.False(encoder.TryDecode32("ZZZZZZZ", out _));
        Assert.False(encoder.TryDecode63(encoder.Encode64(ulong.MaxValue, scramble: false), out _));
        Assert.False(encoder.TryDecode64("ZZZZZZZZZZZZZZ", out _));
    }

    [Fact]
    public void Decode_InvalidCode_ThrowsFormatException()
    {
        var encoder = new IdCodeEncoder(RoundTripSeed);

        Assert.Throws<FormatException>(() => encoder.Decode16("AB"));
        Assert.Throws<FormatException>(() => encoder.Decode31("ZZZZZZZ"));
        Assert.Throws<FormatException>(() => encoder.Decode32("ABCDEF1"));
        Assert.Throws<FormatException>(() => encoder.Decode63("ABC"));
        Assert.Throws<FormatException>(() => encoder.Decode64("ZZZZZZZZZZZZZZ"));
    }

    [Fact]
    public void Encode16_Exhaustive_HasZeroCollisions()
    {
        var encoder = new IdCodeEncoder("Exhaustive16Test");
        var seen = new HashSet<string>(65_536);

        for (int i = 0; i <= ushort.MaxValue; i++)
        {
            string code = encoder.Encode16((ushort)i);
            Assert.Equal(5, code.Length);
            Assert.True(seen.Add(code), $"Collision detected at ID {i}: {code}");
        }
    }

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 9)]
    public void Encode31_BoundaryValues_ProduceExpectedLengths(bool profanitySafe, int expectedLength)
    {
        var encoder = new IdCodeEncoder("Users");

        string zero = encoder.Encode31(0, profanitySafe);
        string max = encoder.Encode31(int.MaxValue, profanitySafe);

        Assert.Equal(expectedLength, zero.Length);
        Assert.Equal(expectedLength, max.Length);
        Assert.NotEqual(zero, max);
    }

    [Theory]
    [InlineData(false, 15)]
    [InlineData(true, 16)]
    public void Encode63_And_Encode64_BoundaryValues_ProduceExpectedLengths(bool profanitySafe, int expectedLength)
    {
        var encoder = new IdCodeEncoder("LedgerEntries");

        string longZero = encoder.Encode63(0L, profanitySafe);
        string longMax = encoder.Encode63(long.MaxValue, profanitySafe);
        string ulongMax = encoder.Encode64(ulong.MaxValue, profanitySafe);

        Assert.Equal(expectedLength, longZero.Length);
        Assert.Equal(expectedLength, longMax.Length);
        Assert.Equal(expectedLength, ulongMax.Length);
        Assert.NotEqual(longMax, ulongMax);
    }

    [Fact]
    public void ProfanitySafe_NeverEmitsVowelsOrY()
    {
        var encoder = new IdCodeEncoder("ProfanityCheck");

        for (int i = 0; i < 10_000; i++)
        {
            string code31 = encoder.Encode31(i, profanitySafe: true);
            string code63 = encoder.Encode63(i * 1_000_000_007L, profanitySafe: true);

            Assert.DoesNotContain(code31, c => VowelsAndY.Contains(c));
            Assert.DoesNotContain(code63, c => VowelsAndY.Contains(c));
        }
    }

    [Fact]
    public void DifferentSeeds_ProduceDifferentCodes_ForSameId()
    {
        var users = new IdCodeEncoder("Users");
        var orders = new IdCodeEncoder("Orders");

        Assert.NotEqual(users.Encode31(1), orders.Encode31(1));
        Assert.NotEqual(users.Encode63(1), orders.Encode63(1));
    }

    [Fact]
    public void PrefixAndSeparator_ArePrependedCorrectly()
    {
        var encoder = new IdCodeEncoder("Invoices", prefix: "INV", separator: "_");
        string code = encoder.Encode31(42);

        Assert.StartsWith("INV_", code);
        Assert.Equal(12, code.Length);
    }

    [Fact]
    public void NegativeInputs_ThrowArgumentOutOfRangeException()
    {
        var encoder = new IdCodeEncoder("Validation");

        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.Encode31(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.Encode63(-1L));
    }

    [Fact]
    public void DependencyInjection_ResolvesKeyedAndFactoryEncoders()
    {
        var services = new ServiceCollection();
        services.AddIdCodeEncoder("DefaultSeed", prefix: "DEF");
        services.AddKeyedIdCodeEncoder("Users", "Users-v1", prefix: "USR");
        services.AddKeyedIdCodeEncoder("Orders", opt =>
        {
            opt.Seed = "Orders-v1";
            opt.Prefix = "ORD";
        });

        using var provider = services.BuildServiceProvider();

        var defaultEncoder = provider.GetRequiredService<IdCodeEncoder>();
        var keyedUsers = provider.GetRequiredKeyedService<IdCodeEncoder>("Users");
        var factory = provider.GetRequiredService<IIdCodeEncoderFactory>();
        var factoryOrders = factory.GetEncoder("Orders");

        Assert.StartsWith("DEF-", defaultEncoder.Encode31(1));
        Assert.StartsWith("USR-", keyedUsers.Encode31(1));
        Assert.StartsWith("ORD-", factoryOrders.Encode31(1));
        Assert.Equal(keyedUsers.Encode31(1), factory.GetEncoder("Users").Encode31(1));
        Assert.False(factory.TryGetEncoder("Missing", out _));
    }
}
