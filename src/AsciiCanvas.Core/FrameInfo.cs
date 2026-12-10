namespace AsciiCanvas;

/// <summary>Metadata for a presented frame.</summary>
/// <param name="Version">Increases with every <see cref="CellCanvas.Present"/> that published a change.</param>
/// <param name="CursorColumn">The column of the cursor.</param>
/// <param name="CursorRow">The row of the cursor.</param>
/// <param name="CursorVisible">True if the cursor should be shown.</param>
/// <param name="CursorShape">The shape of the cursor.</param>
/// <param name="CursorColor">The color of the cursor; <see cref="CellColor.Default"/> for the colors of the cell under it.</param>
/// <param name="CursorBlinks">True if the cursor may blink (the view blinks it only when its own CursorBlink is on too).</param>
public readonly record struct FrameInfo(
    long Version,
    int CursorColumn,
    int CursorRow,
    bool CursorVisible,
    CursorShape CursorShape,
    CellColor CursorColor = default,
    bool CursorBlinks = true);
