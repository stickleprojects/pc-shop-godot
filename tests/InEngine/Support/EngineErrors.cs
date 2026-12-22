using System;
using System.Collections.Generic;
using Godot;
using Godot.Collections;

namespace PcShop.Tests.Support;

/// <summary>Collects what the engine reports as an error (not a warning) while it is in use: GdUnit4 does not fail a test for one, so a test that must see none asks this.</summary>
public sealed partial class EngineErrors : Logger, IDisposable
{
    private readonly object _gate = new();
    private readonly List<string> _seen = new();

    private EngineErrors()
    {
    }

    /// <summary>The errors seen so far, each with where the engine raised it.</summary>
    public IReadOnlyList<string> Seen
    {
        get
        {
            lock (_gate)
            {
                return [.. _seen];
            }
        }
    }

    /// <summary>Starts collecting; disposing stops it.</summary>
    public static EngineErrors Watch()
    {
        var errors = new EngineErrors();
        OS.AddLogger(errors);
        return errors;
    }

    /// <inheritdoc/>
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Array<ScriptBacktrace> scriptBacktraces)
    {
        if (errorType != (int)ErrorType.Warning)
        {
            // the engine may log from another thread (the routing runs off the main one)
            lock (_gate)
            {
                _seen.Add($"{file}:{line} {function}: {code} {rationale}");
            }
        }
    }

    void IDisposable.Dispose()
    {
        OS.RemoveLogger(this);
        Dispose();
    }
}
