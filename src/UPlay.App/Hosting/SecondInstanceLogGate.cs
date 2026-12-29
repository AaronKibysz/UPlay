namespace UPlay.App.Hosting;

/// <summary>
/// Decides when the host must write <c>SECOND_INSTANCE</c> to its own log writer.
/// The primary instance logs the event when it receives a redirected activation, never the
/// secondary process: a second writer could collide with the open log file (RF-10, RF-06).
/// The event is only written after startup reached the ready state, which guarantees that
/// the data folder exists and is writable. Detections that arrive while loading are queued.
/// </summary>
public sealed class SecondInstanceLogGate
{
    private readonly object _gate = new();
    private bool _ready;
    private bool _pending;

    /// <summary>Registers a redirected activation. Returns true if the event must be logged now.</summary>
    public bool RegisterDetection()
    {
        lock (_gate)
        {
            if (_ready)
            {
                return true;
            }

            _pending = true;
            return false;
        }
    }

    /// <summary>Marks startup as ready. Returns true if a queued detection must be logged now.</summary>
    public bool MarkReady()
    {
        lock (_gate)
        {
            if (_ready)
            {
                return false;
            }

            _ready = true;
            var pending = _pending;
            _pending = false;
            return pending;
        }
    }
}
