namespace AsciiCanvas;

/// <summary>How a <see cref="CellFrame"/> looks: the cells the host draws around the grid in place of the frame of the operating system.</summary>
public enum CellFrameStyle
{
    /// <summary>A box around the grid, with the title and the buttons in its top line: one row above and below, one column at each side.</summary>
    Box,

    /// <summary>A plain title row above the grid, with the title at the left and the buttons at the right.</summary>
    Bar,

    /// <summary>A title row above the grid drawn as a line across, with the title and the buttons set in it.</summary>
    Line,
}
