using Todo2026.App.Services.Links;

namespace Todo2026.Tests.Support;

// The shell as tests see it: nothing is ever launched (SECURITY: no test starts a process, a browser or a file). Started records
// every target the opener handed over, in order; ThrowOnStart makes the next launches fail like the shell would (Open LINK 3b).
internal sealed class FakeTargetLauncher : ITargetLauncher
{
    private readonly List<string> _started = [];
    private readonly object _gate = new();

    public Exception? ThrowOnStart { get; set; }

    public IReadOnlyList<string> Started
    {
        get
        {
            lock (_gate)
            {
                return [.. _started];
            }
        }
    }

    // The opener calls this on a worker thread.
    public void Start(string target)
    {
        if (ThrowOnStart is { } failure)
        {
            throw failure;
        }

        lock (_gate)
        {
            _started.Add(target);
        }
    }
}

// Associations as tests decide them: every extension and protocol has a handler unless it is in Missing (compared like
// Windows, ignoring case). An empty extension never has one. Queries records every question in order.
internal sealed class FakeFileAssociation : IFileAssociation
{
    private readonly List<string> _queries = [];
    private readonly object _gate = new();

    public HashSet<string> Missing { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Queries
    {
        get
        {
            lock (_gate)
            {
                return [.. _queries];
            }
        }
    }

    public bool HasHandler(string extensionOrProtocol)
    {
        lock (_gate)
        {
            _queries.Add(extensionOrProtocol);
            return extensionOrProtocol.Length > 0 && !Missing.Contains(extensionOrProtocol);
        }
    }
}
