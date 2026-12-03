namespace Encurtador.Tests.Fakes;

public class FakeTimeProvider : TimeProvider
{
    private DateTimeOffset now;

    public FakeTimeProvider(DateTimeOffset? start = null)
    {
        now = start ?? new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    }

    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }

    public void Advance(TimeSpan amount)
    {
        now += amount;
    }

    public void SetUtcNow(DateTimeOffset value)
    {
        now = value;
    }
}
