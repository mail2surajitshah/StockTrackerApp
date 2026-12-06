public class PollingControl : IPollingControl
{
    private volatile bool _stopped;
    public bool IsStopped => _stopped;
    public void Stop() => _stopped = true;
}