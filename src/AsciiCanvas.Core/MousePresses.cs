namespace AsciiCanvas;

/// <summary>
/// Keeps apart the mouse buttons that were pressed in the grid, whose moves and releases go to the program, and those that
/// were pressed on the window around it (a frame of cells, a drag region), which the program knows nothing of. Pure state,
/// shared by hosts.
/// </summary>
public sealed class MousePresses
{
    private readonly HashSet<MouseButton> _grid = [];
    private readonly HashSet<MouseButton> _window = [];

    /// <summary>The buttons held that were pressed in the grid.</summary>
    public IReadOnlyCollection<MouseButton> HeldInGrid => _grid;

    /// <summary>
    /// A button is pressed. Returns true if the program gets the press: it is in the grid, or a button pressed there is held.
    /// </summary>
    /// <param name="button">The button.</param>
    /// <param name="onWindow">True when the press is on the frame or a drag region, and not in the grid.</param>
    public bool Press(MouseButton button, bool onWindow)
    {
        _grid.Remove(button);
        _window.Remove(button);
        var toProgram = !onWindow || _grid.Count > 0;
        (toProgram ? _grid : _window).Add(button);
        return toProgram;
    }

    /// <summary>
    /// A press moves or resizes the window, or presses a button of the frame: never the program's, whatever is held.
    /// </summary>
    /// <param name="button">The button.</param>
    public void PressOnWindow(MouseButton button)
    {
        _grid.Remove(button);
        _window.Add(button);
    }

    /// <summary>A button is released. Returns true if the program got the press, and so gets the release.</summary>
    /// <param name="button">The button.</param>
    public bool Release(MouseButton button)
    {
        _window.Remove(button);
        return _grid.Remove(button);
    }

    /// <summary>
    /// The mouse moves. Returns true if the program gets the move: over the grid, unless a button pressed on the window is
    /// held, and everywhere while a button pressed in the grid is held.
    /// </summary>
    /// <param name="onWindow">True when the mouse is over the frame, and not over the grid.</param>
    public bool Move(bool onWindow) => _grid.Count > 0 || (!onWindow && _window.Count == 0);

    /// <summary>
    /// The buttons that are held now, as the operating system tells it: a release that never came (the operating system took
    /// it when it moved the window, or it was outside the window) is made up for. Returns the buttons of the grid that are no
    /// longer held, whose release the program has not got.
    /// </summary>
    /// <param name="held">Tells if a button is held.</param>
    public IReadOnlyList<MouseButton> Sync(Func<MouseButton, bool> held)
    {
        ArgumentNullException.ThrowIfNull(held);
        _window.RemoveWhere(button => !held(button));
        List<MouseButton> lost = [.. _grid.Where(button => !held(button))];
        _grid.ExceptWith(lost);
        return lost;
    }
}
