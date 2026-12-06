public interface IPollingControl
{
    bool IsStopped { get; }
    void Stop();
}