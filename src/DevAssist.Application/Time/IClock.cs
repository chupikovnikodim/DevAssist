namespace DevAssist.Application.Time;

public interface IClock
{
    DateTime UtcNow { get; }
}
