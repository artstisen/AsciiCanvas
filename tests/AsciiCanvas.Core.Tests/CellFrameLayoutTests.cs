namespace AsciiCanvas.Tests;

public class CellFrameLayoutTests
{
    [Theory]
    [InlineData(CellFrameStyle.Box, 1, 1, 1, 1)]
    [InlineData(CellFrameStyle.Bar, 0, 1, 0, 0)]
    [InlineData(CellFrameStyle.Line, 0, 1, 0, 0)]
    public void Insets_AreTheCellsTheFrameTakes(CellFrameStyle style, int left, int top, int right, int bottom)
    {
        Assert.Equal((left, top, right, bottom), CellFrameLayout.Insets(style));
    }

    [Fact]
    public void Draw_Box_DrawsTheCornersSidesTitleAndButtons()
    {
        var window = new CellGrid(30, 4);

        CellFrameLayout.Draw(window, new CellFrame(), "Beeline");

        Assert.Equal("┌─ Beeline ────────── ─ □ × ─┐", RowText(window, 0));
        Assert.Equal("│", RowText(window, 1)[..1]);
        Assert.EndsWith("│", RowText(window, 2), StringComparison.Ordinal);
        Assert.Equal("└" + new string('─', 28) + "┘", RowText(window, 3));
        Assert.Equal(new CellStyle(CellColor.BrightGreen), window[3, 0].Style);
        Assert.Equal(new CellStyle(CellColor.BrightBlack), window[0, 0].Style);
    }

    [Fact]
    public void Draw_BarAndLine_DrawTheTopRowOnly()
    {
        var bar = new CellGrid(30, 3);
        var line = new CellGrid(30, 3);

        CellFrameLayout.Draw(bar, new CellFrame { Style = CellFrameStyle.Bar }, "Beeline");
        CellFrameLayout.Draw(line, new CellFrame { Style = CellFrameStyle.Line }, "Beeline");

        Assert.StartsWith(" Beeline ", RowText(bar, 0), StringComparison.Ordinal);
        Assert.EndsWith(" ─ □ ×   ", RowText(bar, 0), StringComparison.Ordinal);
        Assert.StartsWith("── Beeline ──", RowText(line, 0), StringComparison.Ordinal);
        Assert.EndsWith(" ─ □ × ──", RowText(line, 0), StringComparison.Ordinal);
        Assert.Equal(new string(' ', 30), RowText(bar, 1));
        Assert.Equal(new string(' ', 30), RowText(line, 2));
    }

    [Fact]
    public void Draw_ALongTitle_IsCutBeforeTheButtons()
    {
        var window = new CellGrid(24, 3);

        CellFrameLayout.Draw(window, new CellFrame(), "A title much longer than the window");

        Assert.Contains("…", RowText(window, 0), StringComparison.Ordinal);
        Assert.EndsWith(" ─ □ × ─┐", RowText(window, 0), StringComparison.Ordinal);
    }

    [Fact]
    public void Draw_ANarrowWindow_HasNoButtons()
    {
        var window = new CellGrid(12, 3);

        CellFrameLayout.Draw(window, new CellFrame(), "Beeline");

        Assert.DoesNotContain("×", RowText(window, 0), StringComparison.Ordinal);
        Assert.Equal(CellFramePart.Title, CellFrameLayout.PartAt(CellFrameStyle.Box, 9, 0, 12));
    }

    [Theory]
    [InlineData(29, CellFramePart.None)]
    [InlineData(0, CellFramePart.None)]
    [InlineData(28, CellFramePart.Title)]
    [InlineData(27, CellFramePart.Close)]
    [InlineData(26, CellFramePart.Close)]
    [InlineData(25, CellFramePart.Close)]
    [InlineData(24, CellFramePart.Maximize)]
    [InlineData(23, CellFramePart.Maximize)]
    [InlineData(22, CellFramePart.Minimize)]
    [InlineData(21, CellFramePart.Minimize)]
    [InlineData(20, CellFramePart.Title)]
    [InlineData(5, CellFramePart.Title)]
    public void PartAt_TheTopRowOfABox_TellsTheButtonsFromTheTitle(int column, CellFramePart part)
    {
        Assert.Equal(part, CellFrameLayout.PartAt(CellFrameStyle.Box, column, 0, 30));
    }

    [Fact]
    public void PartAt_TheButtonsAreUnderTheirGlyphs()
    {
        var window = new CellGrid(30, 3);
        CellFrameLayout.Draw(window, new CellFrame { Style = CellFrameStyle.Line }, "Beeline");

        Assert.Equal(CellFramePart.Close, CellFrameLayout.PartAt(CellFrameStyle.Line, RowText(window, 0).IndexOf('×'), 0, 30));
        Assert.Equal(CellFramePart.Maximize, CellFrameLayout.PartAt(CellFrameStyle.Line, RowText(window, 0).IndexOf('□'), 0, 30));
        Assert.Equal(CellFramePart.Minimize, CellFrameLayout.PartAt(CellFrameStyle.Line, RowText(window, 0).LastIndexOf(" ─ ", StringComparison.Ordinal) + 1, 0, 30));
    }

    [Fact]
    public void PartAt_BelowTheTopRow_IsNothing()
    {
        Assert.Equal(CellFramePart.None, CellFrameLayout.PartAt(CellFrameStyle.Bar, 5, 1, 30));
        Assert.Equal(CellFramePart.Title, CellFrameLayout.PartAt(CellFrameStyle.Bar, 0, 0, 30));
    }

    [Fact]
    public void Frame_Changed_RaisesFrameChangedOnlyWhenItDiffers()
    {
        using var canvas = new CellCanvas(10, 2);
        List<CellFrame?> raised = [];
        canvas.FrameChanged += raised.Add;

        canvas.Frame = new CellFrame();
        canvas.Frame = new CellFrame();
        canvas.Frame = new CellFrame { Style = CellFrameStyle.Line };
        canvas.Frame = null;

        Assert.Equal([new CellFrame(), new CellFrame { Style = CellFrameStyle.Line }, null], raised);
        Assert.Null(canvas.Frame);
    }

    private static string RowText(CellGrid grid, int row) =>
        string.Concat(Enumerable.Range(0, grid.Columns).Select(x => grid[x, row].Rune.Value == 0 ? " " : grid[x, row].Rune.ToString()));
}
