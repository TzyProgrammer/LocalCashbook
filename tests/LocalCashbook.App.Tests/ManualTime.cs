namespace LocalCashbook.App.Tests;

/// <summary>A clock that only moves when a test says so. It starts at eight in the morning.</summary>
internal sealed class ManualTime(DateOnly today) : TimeProvider
{
    private DateTimeOffset _now = new(today, new TimeOnly(8, 0), TimeSpan.Zero);

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => _now;

    public override long GetTimestamp() => _now.Ticks;

    public void Advance(TimeSpan time) => _now += time;
}
