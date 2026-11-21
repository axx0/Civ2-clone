namespace Model.Core;

/// <summary>
/// Runs the game's turn processing (AI unit actions, switching to the next civ) as a queue of small steps.
/// </summary>
/// <remarks>
/// By default steps run immediately: scheduling a step from outside a step runs the whole queue before
/// returning, so callers (tests, server) see the same result as a direct call. A user interface can turn
/// <see cref="RunImmediately"/> off and call <see cref="RunNext"/> from its frame loop instead, to show each
/// step (e.g. an enemy unit moving) before the next one runs.
/// </remarks>
public class TurnScheduler
{
    private readonly Queue<Action> _steps = new();
    private int _holds;
    private bool _running;

    /// <summary>
    /// Run scheduled steps straight away (true) or only when <see cref="RunNext"/> is called (false)
    /// </summary>
    public bool RunImmediately { get; set; } = true;

    /// <summary>
    /// Steps are waiting to run
    /// </summary>
    public bool HasPendingSteps => _steps.Count > 0;

    /// <summary>
    /// Steps are on hold, e.g. until player input
    /// </summary>
    public bool IsHeld => _holds > 0;

    /// <summary>
    /// Run a step after the ones already waiting (never inside the current step)
    /// </summary>
    public void Schedule(Action step)
    {
        _steps.Enqueue(step);
        RunQueueIfImmediate();
    }

    /// <summary>
    /// Stop running steps until the returned action is called. Use it while the game waits for a decision,
    /// so later steps see the result. Calling the returned action more than once has no further effect.
    /// </summary>
    public Action Hold()
    {
        _holds++;
        var released = false;
        return () =>
        {
            if (released) return;
            released = true;
            _holds--;
            RunQueueIfImmediate();
        };
    }

    /// <summary>
    /// Run the next waiting step
    /// </summary>
    /// <returns>False when nothing ran (no steps, or on hold)</returns>
    public bool RunNext()
    {
        if (_running || IsHeld || !_steps.TryDequeue(out var step)) return false;

        _running = true;
        try
        {
            step();
        }
        finally
        {
            _running = false;
        }

        return true;
    }

    private void RunQueueIfImmediate()
    {
        if (!RunImmediately) return;

        // A step scheduling another one returns here with _running set; the outer loop runs it next
        while (RunNext())
        {
        }
    }
}
