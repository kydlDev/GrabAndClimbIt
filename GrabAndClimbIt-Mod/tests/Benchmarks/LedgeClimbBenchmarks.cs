// LedgeClimbBenchmarks.cs - benchmarks of the ledge climb's game-free hot paths.

using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using GrabAndClimbIt.Features.LedgeClimb.Domain;
using KydlCore.Core;

namespace GrabAndClimbIt.Benchmarks;

/// <summary>
///     Coverage-suite benchmarks (skill microbenchmarking, use case 1) of the ledge climb's game-free hot paths:
///     <see cref="ClimbPath.OffsetAt" /> runs every frame of a climb, <see cref="LedgeRules.Decide" /> at every jump
///     press. Comparison axis: builds before / after (rule 38: no allocation, microseconds at most). The path has the
///     shipped clip's shape (60 samples at 30 fps, the 59-frame clip since 2026-12-06); inputs are fields set in
///     GlobalSetup.
/// </summary>
// Runs: every frame
[MemoryDiagnoser]
public class LedgeClimbBenchmarks
{
    private const int Samples = 60;
    private ClimberState _climber;
    private LedgeLimits _limits;
    private ClimbPath _path;
    private float _rise;
    private LedgeShape _shape;
    private float _standDistance;
    private float _time;
    private float _wallDistance;

    /// <summary>
    ///     Where in the clip the frame is (0 = start, 1 = end): early and late samples exercise the segment search.
    /// </summary>
    [Params(0.1f, 0.9f)]
    public float Progress { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var json = new StringBuilder("{\"samples\":[");
        for (int i = 0; i < Samples; i++)
        {
            float t = i / 30f;
            float k = i / (float)(Samples - 1);
            json.Append(i == 0 ? string.Empty : ",");
            json.Append(string.Format(CultureInfo.InvariantCulture, "[{0},0,{1},{2}]", t, 1.63f * k * k, 0.52f * k));
        }

        json.Append(
            "],\"footLiftStart\":0.36,\"footLiftEnd\":0.38,\"ledgeHeight\":2.0,\"wallDistance\":0.3,\"gripStart\":0.1" +
            "667,\"gripEnd\":1.2667}");
        _path = ClimbPath.Parse(json.ToString(), out _);
        _time = _path.Length * Progress;
        _rise = 1.8f;
        _wallDistance = 0.4f;
        _standDistance = 0.75f;
        _shape = new LedgeShape(true, 0.4f, 2.4f, 1f, true);
        _climber = new ClimberState(true, false, false, 1f);
        _limits = new LedgeLimits(1.8f, 3.8f, new LedgeReach(3.0f, 2.3f, 1.2f), 0.8f, 0.7f, 0.5f);
    }

    [Benchmark]
    public float OffsetAt()
    {
        return _path.OffsetAt(_time, _rise, _wallDistance, _standDistance, 1f).Up;
    }

    [Benchmark]
    public OperationResponse<float> Decide()
    {
        return LedgeRules.Decide(_shape, _climber, _limits);
    }
}
