using System.Diagnostics;

namespace Kvartal.Server;

public sealed class SpeedMeter : ISpeedMeter
{
    private long _windowStart = Stopwatch.GetTimestamp();
    private double _simulated;
    private int _requested;
    private double _actual;

    public double Measure(double gameSeconds, int requested)
    {
        // A new speed starts a new measurement.
        if (requested != _requested)
        {
            _requested = requested;
            _actual = requested;
            Restart();
            return _actual;
        }

        _simulated += gameSeconds;
        // Averaged over a second, single ticks are too jittery.
        var real = Stopwatch.GetElapsedTime(_windowStart).TotalSeconds;
        if (real >= 1)
        {
            _actual = _simulated / real;
            Restart();
        }

        return _actual;
    }

    private void Restart()
    {
        _windowStart = Stopwatch.GetTimestamp();
        _simulated = 0;
    }
}
