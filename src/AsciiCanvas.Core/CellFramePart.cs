namespace AsciiCanvas;

/// <summary>What a cell of a <see cref="CellFrame"/> does when it is pressed (<see cref="CellFrameLayout.PartAt"/>).</summary>
public enum CellFramePart
{
    /// <summary>Not a part of the frame that does anything: a border, or a cell of the grid.</summary>
    None,

    /// <summary>The title row: dragging it moves the window, and a double-click maximizes or restores it.</summary>
    Title,

    /// <summary>The button that minimizes the window.</summary>
    Minimize,

    /// <summary>The button that maximizes the window, or restores it when it is maximized.</summary>
    Maximize,

    /// <summary>The button that closes the window, as the close button of the operating system does.</summary>
    Close,
}
