namespace CryptoStuff.Web.UnitTests.TestSupport;

/// <summary>A clock whose timers go off when a test says so, however long they were set for.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly List<ManualTimer> _timers = [];

    /// <summary>How long each timer still running was set for.</summary>
    public IReadOnlyList<TimeSpan> Running => [.. _timers.Select(timer => timer.DueTime)];

    /// <summary>Sets off every timer still running.</summary>
    public void SetOffTimers()
    {
        foreach (var timer in _timers.ToArray())
        {
            timer.SetOff();
        }
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, () => callback(state), dueTime);
        _timers.Add(timer);
        return timer;
    }

    private sealed class ManualTimer(ManualTimeProvider clock, Action setOff, TimeSpan dueTime) : ITimer
    {
        public TimeSpan DueTime { get; private set; } = dueTime;

        public void SetOff() => setOff();

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            DueTime = dueTime;
            return true;
        }

        public void Dispose() => clock._timers.Remove(this);

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
