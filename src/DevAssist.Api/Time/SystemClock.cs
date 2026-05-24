using DevAssist.Application.Time;

namespace DevAssist.Api.Time;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
