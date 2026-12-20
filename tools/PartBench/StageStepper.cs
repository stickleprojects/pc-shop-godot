using System;
using System.Collections.Generic;

using PcShop.Core;

namespace PcShop.Tools;

/// <summary>
/// Which start-up stage the test bench window (change 0028) is showing: it starts at the first, steps on and back one at a time and stops at the ends. What it shows for
/// a stage is the report's own line (<see cref="PartReportText.StageLine"/>), so the window and the report cannot disagree.
/// </summary>
public sealed class StageStepper
{
    private readonly IReadOnlyList<StageFact> _stages;

    /// <summary>Starts at the first of <paramref name="stages"/>, which must not be empty.</summary>
    /// <param name="stages">The report's stages, in the order they run.</param>
    public StageStepper(IReadOnlyList<StageFact> stages)
    {
        ArgumentNullException.ThrowIfNull(stages);
        _stages = stages.Count > 0 ? stages : throw new ArgumentException("a report has at least one stage", nameof(stages));
    }

    /// <summary>The stage shown, counting from 0.</summary>
    public int Index { get; private set; }

    /// <summary>How many stages there are.</summary>
    public int Count => _stages.Count;

    /// <summary>The one answer shown now.</summary>
    public string Line => PartReportText.StageLine(_stages, Index);

    /// <summary>Goes on to the next stage; false (and stays) at the last.</summary>
    public bool Next()
    {
        if (Index + 1 >= _stages.Count)
        {
            return false;
        }

        Index++;
        return true;
    }

    /// <summary>Goes back to the stage before; false (and stays) at the first.</summary>
    public bool Previous()
    {
        if (Index == 0)
        {
            return false;
        }

        Index--;
        return true;
    }
}
