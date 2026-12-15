using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace HumanId.Benchmarks;

[MemoryDiagnoser]
public class EncoderBenchmarks
{
    private readonly IdCodeEncoder _plainEncoder = new("Users-v1");
    private readonly IdCodeEncoder _prefixedEncoder = new("Users-v1", prefix: "USR");

    [Benchmark(Baseline = true)]
    public string Encode31_Standard() => _plainEncoder.Encode31(1_234_567);

    [Benchmark]
    public string Encode31_ProfanitySafe_Prefixed() => _prefixedEncoder.Encode31(1_234_567, profanitySafe: true);

    [Benchmark]
    public string Encode63_Standard() => _plainEncoder.Encode63(9_876_543_210_123L);

    [Benchmark]
    public string Encode63_ProfanitySafe_Prefixed() => _prefixedEncoder.Encode63(9_876_543_210_123L, profanitySafe: true);

    private string _code31 = string.Empty;
    private string _code63Prefixed = string.Empty;

    [GlobalSetup]
    public void Setup()
    {
        _code31 = _plainEncoder.Encode31(1_234_567);
        _code63Prefixed = _prefixedEncoder.Encode63(9_876_543_210_123L, profanitySafe: true);
    }

    [Benchmark]
    public int Decode31_Standard() => _plainEncoder.Decode31(_code31);

    [Benchmark]
    public long Decode63_ProfanitySafe_Prefixed() => _prefixedEncoder.Decode63(_code63Prefixed, profanitySafe: true);
}

public static class Program
{
    public static void Main(string[] args) => BenchmarkRunner.Run<EncoderBenchmarks>(args: args);
}
