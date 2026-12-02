using System.Text;

namespace AsciiCanvas;

/// <summary>
/// Where the cells of a <see cref="CellFrame"/> go and what they do: the rows and columns it takes around the grid, its cells
/// drawn into a grid as large as the window, and the part of the frame at a cell. Pure, shared by hosts.
/// <para>
/// The frame is drawn in a grid of the whole window: the program's grid sits inside it at (<c>Left</c>, <c>Top</c>) of
/// <see cref="Insets"/>. The top row holds the title from the third column, and the buttons at the right: minimize (─),
/// maximize (□) and close (×). A window too narrow for them shows the title alone.
/// </para>
/// </summary>
public static class CellFrameLayout
{
    // The buttons from the right edge: the column of each glyph, and of the first cell that presses it (the blanks
    // between them belong to the button at their right, so each is easy to hit)
    private const int CloseGlyph = 4;
    private const int MaximizeGlyph = 6;
    private const int MinimizeGlyph = 8;
    private const int TitleStart = 3;

    // The narrowest window that has room for the buttons and a little of the title
    private const int ButtonsMinColumns = 16;

    /// <summary>The rows and columns the frame takes around the grid, at each side.</summary>
    /// <param name="style">The style of the frame.</param>
    public static (int Left, int Top, int Right, int Bottom) Insets(CellFrameStyle style) =>
        style == CellFrameStyle.Box ? (1, 1, 1, 1) : (0, 1, 0, 0);

    /// <summary>
    /// Draws the frame into <paramref name="window"/>, a grid of the whole window (the program's grid with the insets around
    /// it). Only the cells of the frame are written: the top row, and for a box the sides and the bottom row.
    /// </summary>
    /// <param name="window">A grid as large as the window, in cells.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="title">The title, cut to the room left by the buttons.</param>
    public static void Draw(CellGrid window, CellFrame frame, string title)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(title);
        var columns = window.Columns;
        var rows = window.Rows;
        var line = frame.LineStyle;
        var box = frame.Style == CellFrameStyle.Box;
        var bar = frame.Style == CellFrameStyle.Bar;

        // The top row: a line across (a blank row for the bar), with the corners of the box
        for (var x = 0; x < columns; x++)
        {
            window.Put(x, 0, new Rune(bar ? ' ' : '─'), line);
        }

        if (box)
        {
            window.Put(0, 0, new Rune('┌'), line);
            window.Put(columns - 1, 0, new Rune('┐'), line);
        }

        var buttons = columns >= ButtonsMinColumns;
        if (buttons)
        {
            // (a blank before each glyph and after the last, so they read as buttons in the line)
            for (var x = columns - MinimizeGlyph - 1; x <= columns - CloseGlyph + 1; x++)
            {
                window.Put(x, 0, new Rune(' '), line);
            }

            window.Put(columns - MinimizeGlyph, 0, new Rune('─'), line);
            window.Put(columns - MaximizeGlyph, 0, new Rune('□'), line);
            window.Put(columns - CloseGlyph, 0, new Rune('×'), line);
        }

        // The title, with a blank at each side, cut to the room before the buttons (or the right corner)
        var titleStart = bar ? 1 : TitleStart - 1;
        var titleEnd = buttons ? columns - MinimizeGlyph - 2 : columns - 2;
        var room = titleEnd - titleStart - (bar ? 0 : 2);
        if (frame.ShowsTitle && room > 0 && title.Length > 0)
        {
            var text = Cut(title, room);
            var x = titleStart;
            if (!bar)
            {
                window.Put(x++, 0, new Rune(' '), line);
            }

            foreach (var rune in text)
            {
                window.Put(x, 0, rune, frame.TitleStyle);
                x += CharWidth.Of(rune);
            }

            if (!bar)
            {
                window.Put(x, 0, new Rune(' '), line);
            }
        }

        if (!box)
        {
            return;
        }

        // The sides and the bottom row of the box
        for (var y = 1; y < rows - 1; y++)
        {
            window.Put(0, y, new Rune('│'), line);
            window.Put(columns - 1, y, new Rune('│'), line);
        }

        if (rows > 1)
        {
            for (var x = 1; x < columns - 1; x++)
            {
                window.Put(x, rows - 1, new Rune('─'), line);
            }

            window.Put(0, rows - 1, new Rune('└'), line);
            window.Put(columns - 1, rows - 1, new Rune('┘'), line);
        }
    }

    // The characters of the title that have cells (no control characters or combining marks), cut to the room with "…"
    private static List<Rune> Cut(string title, int room)
    {
        List<Rune> runes = [.. title.EnumerateRunes().Where(rune => CharWidth.Of(rune) > 0)];
        if (runes.Sum(CharWidth.Of) <= room)
        {
            return runes;
        }

        var used = 0;
        List<Rune> cut = [.. runes.TakeWhile(rune => (used += CharWidth.Of(rune)) <= room - 1)];
        cut.Add(new Rune('…'));
        return cut;
    }

    /// <summary>The part of the frame at a cell of the whole window: a button, the title row, or nothing.</summary>
    /// <param name="style">The style of the frame.</param>
    /// <param name="column">The column of the cell in the whole window.</param>
    /// <param name="row">The row of the cell in the whole window.</param>
    /// <param name="columns">The columns of the whole window.</param>
    public static CellFramePart PartAt(CellFrameStyle style, int column, int row, int columns)
    {
        if (row != 0 || column < 0 || column >= columns)
        {
            return CellFramePart.None;
        }

        if (columns >= ButtonsMinColumns)
        {
            var fromRight = columns - column;
            if (fromRight is >= CloseGlyph - 1 and <= CloseGlyph + 1)
            {
                return CellFramePart.Close;
            }

            if (fromRight == MaximizeGlyph || fromRight == MaximizeGlyph + 1)
            {
                return CellFramePart.Maximize;
            }

            if (fromRight == MinimizeGlyph || fromRight == MinimizeGlyph + 1)
            {
                return CellFramePart.Minimize;
            }
        }

        // (the corners of a box are its border, not the title)
        return style == CellFrameStyle.Box && (column == 0 || column == columns - 1) ? CellFramePart.None : CellFramePart.Title;
    }
}
