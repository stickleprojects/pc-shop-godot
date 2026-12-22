using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PcShop.Core.Cables;

namespace PcShop.Controller;

/// <summary>
/// Lays cables off the main thread (change 0038, R8; the plan's rules for the first worker thread). A request is asked for on the main thread, built there from the cables as they are then,
/// routed on one worker, and applied on the main thread by <see cref="Pump"/>, which the game calls every frame. One request runs at a time, so that each is applied before the next is built;
/// the others wait their turn, and are built only when it comes. The worker is given plain immutable data (<see cref="CableWork"/>) and touches no node and no engine object. A result of a request
/// made before <see cref="Cancel"/> is dropped, so a machine that has changed is never drawn with cables laid for the old one.
/// </summary>
public sealed class CableLayer : IDisposable
{
    private readonly ICableRouter _router;
    private readonly object _gate = new();
    private readonly Queue<Pending> _waiting = new();
    private readonly ConcurrentQueue<Done> _done = new();
    private readonly ManualResetEventSlim _idle = new(true);
    private int _generation;
    private bool _running;

    /// <summary>A layer that lays with <paramref name="router"/>.</summary>
    public CableLayer(ICableRouter router)
    {
        ArgumentNullException.ThrowIfNull(router);
        _router = router;
    }

    /// <summary>True while a request waits, runs, or has an answer not yet applied.</summary>
    public bool IsBusy
    {
        get
        {
            lock (_gate)
            {
                return _running || _waiting.Count > 0 || !_done.IsEmpty;
            }
        }
    }

    /// <summary>The thread that routed the last request: tests read it to see that routing did not run on the main thread.</summary>
    public int LastWorkerThread { get; private set; }

    /// <summary>Asks for cables to be laid: <paramref name="build"/> runs on the main thread when the request's turn comes, and <paramref name="apply"/> gets the results on the main thread, in a later <see cref="Pump"/>.</summary>
    public void Request(Func<CableWork> build, Action<IReadOnlyList<LaidJob>> apply)
    {
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(apply);
        lock (_gate)
        {
            _waiting.Enqueue(new Pending(build, apply, _generation));
            _idle.Reset();
        }
    }

    /// <summary>Drops every request: the ones waiting are forgotten and the answer of the one running is never applied.</summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _generation++;
            _waiting.Clear();
            while (_done.TryDequeue(out _))
            {
            }

            if (!_running)
            {
                _idle.Set();
            }
        }
    }

    /// <summary>Main thread, every frame: applies the answers that have come, then starts the next request that waits.</summary>
    public void Pump()
    {
        while (_done.TryDequeue(out var done))
        {
            // a request made before a cancel has no one to answer to
            if (done.Generation == _generation)
            {
                done.Apply(done.Results);
            }
        }

        Pending? next = null;
        lock (_gate)
        {
            // a request is built only once the answer before it has been applied: an answer can arrive after the loop above has looked
            if (!_running && _waiting.Count > 0 && _done.IsEmpty)
            {
                next = _waiting.Dequeue();
                _running = true;
            }
        }

        if (next is { } pending)
        {
            Start(pending);
        }
        else
        {
            lock (_gate)
            {
                if (!_running && _waiting.Count == 0 && _done.IsEmpty)
                {
                    _idle.Set();
                }
            }
        }
    }

    /// <summary>Waits, up to <paramref name="timeout"/>, until every request has been applied or dropped, pumping as it waits; for a test on the thread that owns the layer. True when it is idle.</summary>
    public bool WaitUntilIdle(TimeSpan timeout)
    {
        var until = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < until)
        {
            Pump();
            if (!IsBusy)
            {
                return true;
            }

            Thread.Sleep(1);
        }

        return false;
    }

    /// <inheritdoc />
    public void Dispose() => _idle.Dispose();

    private void Start(Pending pending)
    {
        var work = pending.Build();
        _ = Task.Run(() =>
        {
            LastWorkerThread = Environment.CurrentManagedThreadId;
            IReadOnlyList<LaidJob> results;
            try
            {
                results = CableLaying.Lay(_router, work);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                results = [.. work.Jobs.Select(job => new LaidJob(job.CableId, null, e.Message, job.Radius))];
            }

            lock (_gate)
            {
                _done.Enqueue(new Done(pending.Generation, pending.Apply, results));
                _running = false;
            }
        });
    }

    private sealed record Pending(Func<CableWork> Build, Action<IReadOnlyList<LaidJob>> Apply, int Generation);

    private sealed record Done(int Generation, Action<IReadOnlyList<LaidJob>> Apply, IReadOnlyList<LaidJob> Results);
}
