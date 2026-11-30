namespace AsciiCanvas;

/// <summary>
/// Finds the size of a window that its whole cells fill, after the size of the cells or the frame has changed. The size before
/// it was made smaller is remembered and measured from until the window is resized otherwise, so changes back and forth do not
/// make the window smaller each time. Pure math, shared by hosts. Not thread-safe: for the UI thread.
/// </summary>
public sealed class GridSnap
{
    // A window can get a size a little other than the one asked for (pixels of the screen)
    private const double SameSize = 1.5;

    /// <summary>
    /// What a window is larger than its cells, in pixels, so the cells counted from the window are not one fewer by a rounding
    /// of the sizes.
    /// </summary>
    public const double Slack = 0.5;

    private (double Width, double Height)? _base;
    private (double Width, double Height)? _snapped;
    private (double Width, double Height)? _before;

    /// <summary>Tells the size of the window before a change. Further changes before <see cref="End"/> belong to the same one.</summary>
    /// <param name="width">The width of the client area in pixels.</param>
    /// <param name="height">The height of the client area in pixels.</param>
    /// <returns>True for the first change since <see cref="End"/>.</returns>
    public bool Begin(double width, double height)
    {
        if (_before is not null)
        {
            return false;
        }

        _before = (width, height);
        return true;
    }

    /// <summary>Finds the size that whole cells fill, after the change that <see cref="Begin"/> told of.</summary>
    /// <param name="width">The width of the client area in pixels (a frame put on or taken off may have changed it).</param>
    /// <param name="height">The height of the client area in pixels.</param>
    /// <param name="cellWidth">The width of a cell in pixels.</param>
    /// <param name="cellHeight">The height of a cell in pixels.</param>
    /// <returns>The size to give the client area, or null to leave it as it is.</returns>
    public (double Width, double Height)? End(double width, double height, double cellWidth, double cellHeight)
    {
        if (_before is not { } before)
        {
            return null;
        }

        _before = null;
        if (!double.IsFinite(width) || !double.IsFinite(height) || !double.IsFinite(cellWidth) || !double.IsFinite(cellHeight) ||
            width < cellWidth || height < cellHeight || cellWidth <= 0 || cellHeight <= 0)
        {
            return null;
        }

        // (as it was left: measured from the size before it was made smaller, with what a frame has added or taken now)
        var from = _snapped is { } snapped && _base is { } kept && IsSame(before, snapped)
            ? (Width: kept.Width + (width - before.Width), Height: kept.Height + (height - before.Height))
            : (Width: width, Height: height);
        if (from.Width < cellWidth || from.Height < cellHeight)
        {
            from = (width, height);
        }

        var (columns, rows) = GridLayout.CountFor(from.Width, from.Height, cellWidth, cellHeight);
        var target = (Width: (columns * cellWidth) + Slack, Height: (rows * cellHeight) + Slack);
        _base = from;
        _snapped = target;

        // (nearly the size it has is enough only when all the cells are in it: less than a pixel can be the last column)
        return IsSame(target, (width, height)) && GridLayout.CountFor(width, height, cellWidth, cellHeight) == (columns, rows)
            ? null
            : target;
    }

    /// <summary>Gives up a change that <see cref="Begin"/> told of (the window is maximized or in full screen): its size is not changed.</summary>
    public void Cancel() => _before = null;

    /// <summary>Forgets the size remembered, and a change begun: the window was given another size on purpose.</summary>
    public void Forget() => _base = _snapped = _before = null;

    private static bool IsSame((double Width, double Height) one, (double Width, double Height) other) =>
        Math.Abs(one.Width - other.Width) <= SameSize && Math.Abs(one.Height - other.Height) <= SameSize;
}
