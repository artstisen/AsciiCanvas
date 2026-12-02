namespace AsciiCanvas;

/// <summary>
/// A frame of cells that the host draws around the grid, in place of the title bar and border of the operating system
/// (<see cref="CellCanvas.Frame"/>): a box, a title bar or a line, in the font of the cells, with the title of the window
/// (<see cref="CellCanvas.Title"/>) and buttons to minimize, maximize and close it. The grid of the program stays as it is,
/// inside the frame, so scrolling, the scrollback and the pinned rows work as without it.
/// </summary>
public sealed record CellFrame
{
    /// <summary>How the frame looks. <see cref="CellFrameStyle.Box"/> by default.</summary>
    public CellFrameStyle Style { get; init; } = CellFrameStyle.Box;

    /// <summary>The style of the lines and the buttons. Bright black (gray) by default.</summary>
    public CellStyle LineStyle { get; init; } = new(CellColor.BrightBlack);

    /// <summary>The style of the title. Bright green by default.</summary>
    public CellStyle TitleStyle { get; init; } = new(CellColor.BrightGreen);

    /// <summary>
    /// Whether the frame shows <see cref="CellCanvas.Title"/>. True by default; false leaves the title row with the lines and
    /// the buttons only, while the window keeps its title for the taskbar and the window switcher.
    /// </summary>
    public bool ShowsTitle { get; init; } = true;

    /// <summary>Tells if two frames (null: the frame of the operating system) take the same room, and differ at most in their styles.</summary>
    /// <param name="one">A frame.</param>
    /// <param name="other">Another frame.</param>
    public static bool TakesSameRoom(CellFrame? one, CellFrame? other) => one?.Style == other?.Style;
}
