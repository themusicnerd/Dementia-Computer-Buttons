namespace DementiaComputerButtons.Core.Services;

/// <summary>Recognises one long press, followed by optional volume repeats, using monotonic time.</summary>
public sealed class ButtonPressTiming(long startedMilliseconds, double thresholdMilliseconds)
{
    private readonly double _threshold = Math.Clamp(thresholdMilliseconds, 500, 10000);
    private bool _longPressSent;

    public string? NextGesture(long nowMilliseconds, bool repeat)
    {
        if (nowMilliseconds - startedMilliseconds < _threshold) return null;
        if (!_longPressSent)
        {
            _longPressSent = true;
            return "LONG";
        }
        return repeat ? "REPEAT" : null;
    }
}
