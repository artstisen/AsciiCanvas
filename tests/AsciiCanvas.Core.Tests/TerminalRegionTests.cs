namespace AsciiCanvas.Tests;

public class TerminalRegionTests
{
    [Fact]
    public void WriteLine_WithABottomMargin_ScrollsOnlyTheRowsAbove_AndKeepsThemInTheScrollback()
    {
        using var canvas = new CellCanvas(5, 4) { ScrollbackLimit = 10 };
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        canvas.Write(0, 3, "input");

        output.WriteLine("one");
        output.WriteLine("two");
        output.WriteLine("three");
        output.WriteLine("four");

        Assert.Equal(["three", "four ", "     ", "input"], Rows(canvas));
        Assert.Equal(2, canvas.ScrollbackCount);
        Assert.Equal(2, output.CursorRow);
    }

    [Fact]
    public void Write_WithALeftMargin_StartsEachLineAfterIt_AlsoWhereALongLineWraps()
    {
        using var canvas = new CellCanvas(6, 3);
        var output = new TextTerminal(canvas) { MarginLeft = 2 };

        output.WriteLine("ab");
        output.Write("cdefgh");

        Assert.Equal(["  ab  ", "  cdef", "  gh  "], Rows(canvas));
        Assert.Equal(4, output.CursorColumn);
    }

    [Fact]
    public void Write_WithALeftMargin_ReturnsAndTabsFromTheMargin()
    {
        using var canvas = new CellCanvas(12, 1);
        var output = new TextTerminal(canvas) { MarginLeft = 1 };

        // (\r goes back to the margin; the tab stop is 8 columns from it)
        output.Write("abc\rX\tY");

        Assert.Equal([" X       Y  "], Rows(canvas));
    }

    [Fact]
    public void Clear_WithALeftMargin_PutsTheCursorAfterIt_AndTheScrollbackKeepsTheGutterBlank()
    {
        using var canvas = new CellCanvas(4, 2) { ScrollbackLimit = 10 };
        var output = new TextTerminal(canvas) { MarginLeft = 1 };

        output.WriteLine("a");
        output.WriteLine("b");
        output.WriteLine("c");
        Assert.Equal(2, canvas.ScrollbackCount);
        output.Clear();

        Assert.Equal((1, 0), (output.CursorColumn, output.CursorRow));
    }

    [Fact]
    public void MarginLeft_WiderThanTheCanvas_LeavesOneColumn()
    {
        using var canvas = new CellCanvas(3, 2);
        var output = new TextTerminal(canvas) { MarginLeft = 10 };

        output.Write("xy");

        Assert.Equal(["  x", "  y"], Rows(canvas));
    }

    [Fact]
    public void WriteLine_WithATopMarginBeyondTheCanvas_StaysOnTheLastRow_AndLeavesTheRowsAbove()
    {
        using var canvas = new CellCanvas(5, 3) { ScrollbackLimit = 10 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        canvas.Write(0, 0, "out");

        input.Write("ls");
        Assert.Equal(["out  ", "     ", "ls   "], Rows(canvas));

        input.WriteLine();

        Assert.Equal(["out  ", "     ", "     "], Rows(canvas));
        Assert.Equal(2, input.CursorRow);
        Assert.Equal(0, canvas.ScrollbackCount);
    }

    [Fact]
    public void Clear_WithMargins_ClearsOnlyTheRowsBetweenThem()
    {
        using var canvas = new CellCanvas(3, 3);
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        output.WriteLine("aaa");
        canvas.Write(0, 2, "bot");

        output.Clear();

        Assert.Equal(["   ", "   ", "bot"], Rows(canvas));
        Assert.Equal((0, 0), (output.CursorColumn, output.CursorRow));
    }

    [Fact]
    public void Pen_GivesATerminalItsOwnStyle_WithoutChangingTheCanvasPen()
    {
        using var canvas = new CellCanvas(5, 2);
        var green = new CellStyle(CellColor.BrightGreen);
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue, Pen = green };

        output.Write("out");
        input.Write("in");
        input.Style = input.Style with { Attributes = CellAttributes.Bold };

        Assert.Equal(CellColor.Default, canvas.GetCell(0, 0).Style.Foreground);
        Assert.Equal(CellColor.BrightGreen, canvas.GetCell(0, 1).Style.Foreground);
        Assert.Equal(CellAttributes.Bold, input.Pen?.Attributes);
        Assert.Equal(CellAttributes.None, canvas.Pen.Attributes);
    }

    [Fact]
    public async Task ReadKeyAsync_AfterTheCanvasIsResized_RaisesResized()
    {
        using var canvas = new CellCanvas(5, 3);
        var terminal = new TextTerminal(canvas);
        var resized = 0;
        terminal.Resized += () => resized++;
        canvas.Resize(6, 4);
        canvas.Input.Post(new TextEvent("a"));

        var key = await terminal.ReadKeyAsync(TestContext.Current.CancellationToken);

        Assert.Equal("a", key.Text);
        Assert.Equal(1, resized);
    }

    [Fact]
    public async Task ReadKeyAsync_WhenCloseIsRequested_RaisesCloseRequested_AndReadsOn()
    {
        using var canvas = new CellCanvas(5, 3);
        var terminal = new TextTerminal(canvas);
        var requested = 0;
        terminal.CloseRequested += () => requested++;
        canvas.Input.Post(new CloseRequestedEvent());
        canvas.Input.Post(new TextEvent("a"));

        var key = await terminal.ReadKeyAsync(TestContext.Current.CancellationToken);

        Assert.Equal("a", key.Text);
        Assert.Equal(1, requested);
    }

    [Fact]
    public void KeyAvailable_WhenCloseIsRequested_RaisesCloseRequested()
    {
        using var canvas = new CellCanvas(5, 3);
        var terminal = new TextTerminal(canvas);
        var requested = 0;
        terminal.CloseRequested += () => requested++;
        canvas.Input.Post(new CloseRequestedEvent());

        Assert.False(terminal.KeyAvailable);
        Assert.Equal(1, requested);
    }

    [Fact]
    public void Write_AfterACanvasMadeShorterMovedTheContentUp_ContinuesOnTheSameLine()
    {
        using var canvas = new CellCanvas(5, 6) { ScrollbackLimit = 10 };
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        output.WriteLine("one");
        output.Write("two");
        input.Write(">");

        canvas.Resize(5, 5);
        output.Write("!");

        Assert.Equal(["two! ", "     ", "     ", "     ", ">    "], Rows(canvas));
        Assert.Equal(1, canvas.ScrollbackCount);
    }

    [Fact]
    public void CopyFrame_ScrolledBackWithAPinnedRow_KeepsThatRowAndTheCursorInIt()
    {
        using var canvas = new CellCanvas(3, 3) { ScrollbackLimit = 10, ScrollbackPinnedRows = 1 };
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        output.WriteLine("ccc");
        input.Write("> ");

        canvas.ScrollbackOffset = 2;
        var grid = new CellGrid(1, 1);
        var frame = canvas.CopyFrame(grid);

        Assert.Equal(["aaa", "bbb", ">"], ViewRows(grid));
        Assert.Equal((2, 2, true), (frame.CursorColumn, frame.CursorRow, frame.CursorVisible));
    }

    [Fact]
    public void Resize_Smaller_WithPinnedRows_TakesTheBlankRowsAboveThemFirst()
    {
        using var canvas = new CellCanvas(3, 7) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2 };
        var output = new TextTerminal(canvas) { MarginBottom = 2 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        canvas.Write(0, 5, "---");
        input.Write(">");

        canvas.Resize(3, 5);

        Assert.Equal(["aaa", "bbb", "   ", "---", ">  "], Rows(canvas));
        Assert.Equal(0, canvas.ScrollbackCount);
        Assert.Equal(4, canvas.CursorRow);
    }

    [Fact]
    public void Resize_Smaller_WithPinnedRows_ThenMovesTheTopRowsIntoTheScrollback_LeavingARowForTheNextLine()
    {
        using var canvas = new CellCanvas(3, 6) { ScrollbackLimit = 10, ScrollbackPinnedRows = 1 };
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        output.WriteLine("ccc");
        input.Write(">");

        canvas.Resize(3, 3);
        output.Write("d");

        Assert.Equal(["ccc", "d  ", ">  "], Rows(canvas));
        Assert.Equal(2, canvas.ScrollbackCount);
    }

    [Fact]
    public void Resize_Larger_WithPinnedRows_MovesThemToTheNewBottom()
    {
        using var canvas = new CellCanvas(3, 4) { ScrollbackPinnedRows = 2 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        canvas.Write(0, 0, "aaa");
        canvas.Write(0, 2, "---");
        input.Write(">");

        canvas.Resize(3, 6);
        input.Write("x");

        Assert.Equal(["aaa", "   ", "   ", "   ", "---", ">x "], Rows(canvas));
        Assert.Equal(5, canvas.CursorRow);
    }

    [Fact]
    public void Resize_LowerThanThePinnedRows_AndLargerAgain_KeepsTheLastOfThemAtTheBottom_AndTheLinesAboveInTheScrollback()
    {
        using var canvas = new CellCanvas(3, 6) { ScrollbackLimit = 10, ScrollbackPinnedRows = 3 };
        var output = new TextTerminal(canvas) { MarginBottom = 3 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        canvas.Write(0, 3, "---");
        canvas.Write(0, 4, "iii");
        input.Write(">");

        canvas.Resize(3, 2);

        Assert.Equal(["iii", ">  "], Rows(canvas));
        // (the lines written, whole, with the cursor on the input line: "aaa" and "bbb", not "---", and no blank row)
        Assert.Equal(2, canvas.ScrollbackCount);

        canvas.Resize(3, 6);
        input.Write("x");

        Assert.Equal(["   ", "   ", "   ", "   ", "iii", ">x "], Rows(canvas));
        Assert.Equal(5, canvas.CursorRow);
        Assert.Equal(["aaa", "bbb"], Scrollback(canvas));
    }

    [Fact]
    public void Resize_LowerThanThePinnedRows_AfterAWholeLine_PutsTheLineInTheScrollback_SoTheNextIsNotWrittenOverIt()
    {
        using var canvas = new CellCanvas(10, 6) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2 };
        var output = new TextTerminal(canvas) { MarginBottom = 2 };
        output.WriteLine("one");

        canvas.Resize(10, 2);
        (output.MarginBottom, canvas.ScrollbackPinnedRows) = (1, 1);
        output.WriteLine("two");

        // (one row scrolls in this window: the lines read one at a time, the oldest first)
        canvas.Present();
        Assert.Equal(2, canvas.ScrollbackCount);
        string Back(int offset)
        {
            canvas.ScrollbackOffset = offset;
            var grid = new CellGrid(1, 1);
            canvas.CopyFrame(grid);
            return ViewRows(grid)[0];
        }

        Assert.Equal(("one", "two"), (Back(2), Back(1)));
    }

    [Fact]
    public void Resize_LowerThanThePinnedRows_InTheMiddleOfALine_AndHigherAgain_KeepsTheLineWhole()
    {
        using var canvas = new CellCanvas(3, 8) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2 };
        var output = new TextTerminal(canvas) { MarginBottom = 2 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        input.Write(">");
        output.WriteLine("aaa");
        output.Write("cc");

        canvas.Resize(3, 2);
        canvas.Resize(3, 8);
        output.WriteLine("c");
        output.Write("ddd");

        Assert.Equal(["ccc", "ddd", "   ", "   ", "   ", "   ", "   ", ">  "], Rows(canvas));
        Assert.Equal(["aaa"], Scrollback(canvas));
    }

    [Fact]
    public void Resize_LowerThanThePinnedRows_InTheMiddleOfALine_AndFewerPinnedRows_KeepsTheLineWhole_AboveThem()
    {
        using var canvas = new CellCanvas(3, 8) { ScrollbackLimit = 10, ScrollbackPinnedRows = 3 };
        var output = new TextTerminal(canvas) { MarginBottom = 3 };
        output.WriteLine("aaa");
        output.Write("cc");

        canvas.Resize(3, 2);
        canvas.Write(0, 1, ">");
        // (as a program does that keeps its pinned rows lower than the canvas)
        output.MarginBottom = 1;
        canvas.ScrollbackPinnedRows = 1;
        output.Write("c");

        Assert.Equal(["ccc", ">  "], Rows(canvas));
        Assert.Equal(1, canvas.ScrollbackCount);
    }

    [Fact]
    public void Resize_LowerThanThePinnedRows_AgainAndAgain_PutsNoBlankRowInTheScrollback()
    {
        using var canvas = new CellCanvas(3, 8) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2 };
        var output = new TextTerminal(canvas) { MarginBottom = 2 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        input.Write(">");

        foreach (var rows in (int[])[2, 8, 1, 8, 2, 8])
        {
            canvas.Resize(3, rows);
        }

        output.Write("c");

        // (the whole lines in the scrollback once, and the next line under them, not over the last)
        Assert.Equal(["c  ", "   ", "   ", "   ", "   ", "   ", "   ", ">  "], Rows(canvas));
        Assert.Equal(["aaa", "bbb"], Scrollback(canvas));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void CopyFrame_ScrolledBack_InACanvasNoHigherThanThePinnedRows_ShowsThePinnedRows(int rows)
    {
        using var canvas = new CellCanvas(3, 6) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2 };
        var output = new TextTerminal(canvas) { MarginBottom = 2 };
        for (var i = 0; i < 6; i++)
        {
            output.WriteLine("l" + i);
        }

        canvas.Write(0, 4, "iii");
        canvas.Write(0, 5, ">");
        canvas.Resize(3, rows);

        canvas.ScrollbackOffset = 2;
        var grid = new CellGrid(1, 1);
        canvas.CopyFrame(grid);

        string[] pinned = ["iii", ">"];
        Assert.Equal(pinned[^rows..], ViewRows(grid));
    }

    [Fact]
    public void Resize_Larger_WhenThePinnedRowsFillTheCanvas_MovesThemToTheNewBottom()
    {
        using var canvas = new CellCanvas(3, 2) { ScrollbackPinnedRows = 2 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue };
        canvas.Write(0, 0, "---");
        input.Write(">");

        canvas.Resize(3, 4);

        Assert.Equal(["   ", "   ", "---", ">  "], Rows(canvas));
        Assert.Equal(3, canvas.CursorRow);
    }

    [Fact]
    public void Resize_VeryLow_WithTheCursorAboveThePinnedRows_AndLargerAndSmallerAgain_KeepsTheCursorOnTheCanvas()
    {
        using var canvas = new CellCanvas(40, 10) { ScrollbackLimit = 100, ScrollbackPinnedRows = 3 };
        var output = new TextTerminal(canvas) { MarginBottom = 3 };
        canvas.Write(0, 8, "info");
        for (var i = 0; i < 12; i++)
        {
            output.WriteLine("line " + i);
        }

        canvas.Resize(40, 3);
        output.WriteLine("more");
        foreach (var rows in (int[])[8, 4, 36, 4])
        {
            canvas.Resize(40, rows);
            Assert.InRange(canvas.CursorRow, 0, rows - 1);
        }
    }

    [Fact]
    public async Task Write_WhileAnotherThreadResizes_NeverThrows()
    {
        using var canvas = new CellCanvas(40, 50);
        var output = new TextTerminal(canvas) { MarginBottom = 1 };
        var input = new TextTerminal(canvas) { MarginTop = int.MaxValue, MarginLeft = 30 };
        using var stop = new CancellationTokenSource();
        var resizing = Task.Run(() =>
        {
            for (var i = 0; !stop.IsCancellationRequested; i++)
            {
                canvas.Resize(i % 2 == 0 ? 2 : 40, i % 2 == 0 ? 3 : 50);
                while (canvas.Input.TryRead(out _))
                {
                }
            }
        }, TestContext.Current.CancellationToken);
        try
        {
            for (var i = 0; i < 20000; i++)
            {
                input.Write("\rx");
                output.Write("y\n");
                input.SetCursorPosition(1, 49);
            }
        }
        finally
        {
            await stop.CancelAsync();
            await resizing;
        }
    }

    [Fact]
    public async Task Write_ATab_WhileAnotherThreadMakesTheCanvasNarrower_GoesOn()
    {
        using var canvas = new CellCanvas(100, 20);
        var output = new TextTerminal(canvas);
        using var stop = new CancellationTokenSource();
        var writes = 0;
        var writing = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                output.Write("\tabc\n");
                Interlocked.Increment(ref writes);
            }
        }, TestContext.Current.CancellationToken);
        var ended = true;
        for (var i = 0; i < 50 && ended; i++)
        {
            canvas.Resize(5, 20);
            var before = Volatile.Read(ref writes);
            ended = SpinWait.SpinUntil(() => Volatile.Read(ref writes) > before + 1, TimeSpan.FromSeconds(5));
            canvas.Resize(100, 20);
            while (canvas.Input.TryRead(out _))
            {
            }
        }

        await stop.CancelAsync();
        await writing;
        Assert.True(ended);
    }

    [Fact]
    public async Task ReadLine_ATabInThePrompt_WhileAnotherThreadMakesTheCanvasNarrower_GoesOn()
    {
        for (var round = 0; round < 60; round++)
        {
            using var canvas = new CellCanvas(200, 10);
            var terminal = new TextTerminal(canvas);
            var reading = Task.Run(async () => await terminal.ReadLineAsync(string.Concat(Enumerable.Repeat("a\t", 300))), TestContext.Current.CancellationToken);
            Thread.SpinWait(Random.Shared.Next(60000));
            canvas.Resize(5, 10);
            canvas.Input.Post(new KeyEvent(Key.Enter));
            await reading.WaitAsync(TimeSpan.FromSeconds(8), TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Write_WithAResizeInBetween_LosesNoLine_AndKeepsThemInOrder()
    {
        for (var round = 0; round < 30; round++)
        {
            using var canvas = new CellCanvas(40, 50) { ScrollbackLimit = 1000 };
            var output = new TextTerminal(canvas) { AutoPresent = false };
            var resizing = Task.Run(() =>
            {
                Thread.SpinWait(Random.Shared.Next(200000));
                canvas.Resize(40, 20);
            }, TestContext.Current.CancellationToken);
            for (var i = 1; i <= 400; i++)
            {
                output.WriteLine("L" + i);
            }

            await resizing;
            canvas.Present();
            canvas.ScrollbackOffset = int.MaxValue;
            List<string> lines = [];
            while (true)
            {
                var grid = new CellGrid(1, 1);
                canvas.CopyFrame(grid);
                var offset = canvas.ScrollbackOffset;
                if (offset == 0)
                {
                    lines.AddRange(ViewRows(grid));
                    break;
                }

                lines.Add(ViewRows(grid)[0]);
                canvas.ScrollBack(-1);
            }

            Assert.Equal(Enumerable.Range(1, 400).Select(i => "L" + i), lines.Where(line => line.Length > 0));
        }
    }

    [Fact]
    public void Update_PresentsAfterIt_OnceAndWithoutTheLock()
    {
        using var canvas = new CellCanvas(10, 2) { ScrollbackLimit = 10 };
        var output = new TextTerminal(canvas);
        output.WriteLine("a");
        var presented = 0;
        canvas.Presented += () =>
        {
            // (without the lock: another thread gets in meanwhile)
            var other = new Thread(() => _ = canvas.Columns);
            other.Start();
            presented += other.Join(TimeSpan.FromSeconds(2)) ? 1 : 100;
        };

        canvas.Update(() =>
        {
            output.Write("b");
            canvas.Update(() => output.Write("c"));
            Assert.Equal(0, presented);
            Assert.Equal((10, 2), (canvas.Columns, canvas.Rows));
        });

        Assert.Equal(1, presented);
        Assert.Equal("bc        ", Rows(canvas)[1]);
        // An exception goes on, and what was drawn is presented next
        Assert.Throws<InvalidOperationException>(() => canvas.Update(() =>
        {
            output.Write("d");
            throw new InvalidOperationException();
        }));
        Assert.Equal(2, presented);
        output.Write("e");
        Assert.Equal("bcde      ", Rows(canvas)[1]);
        // (and a view that was moved is told)
        for (var i = 0; i < 5; i++)
        {
            output.WriteLine();
        }

        presented = 0;
        Assert.Throws<InvalidOperationException>(() => canvas.Update(() =>
        {
            canvas.ScrollbackOffset = 2;
            throw new InvalidOperationException();
        }));
        Assert.Equal(1, presented);
    }

    [Fact]
    public void Clear_WithATopMargin_GoesToTheTopOfTheRegion_AndLeavesTheRowsAboveIt()
    {
        using var canvas = new CellCanvas(5, 6);
        canvas.Write(0, 0, "above");
        canvas.Write(0, 5, "below");
        var output = new TextTerminal(canvas) { MarginTop = 2, MarginBottom = 1 };
        output.Write("x\ny\nz\nw");

        output.Clear();
        output.Write("new");

        Assert.Equal(["above", "     ", "new  ", "     ", "     ", "below"], Rows(canvas));
        output.SetCursorPosition(-3, -3);
        Assert.Equal((0, 2), (output.CursorColumn, output.CursorRow));
        output.SetCursorPosition(99, 99);
        Assert.Equal((5, 4), (output.CursorColumn, output.CursorRow));
        // (a margin below zero is none)
        output.MarginBottom = -4;
        output.SetCursorPosition(0, 99);
        Assert.Equal(5, output.CursorRow);
    }

    [Fact]
    public void WriteLine_WithPinnedRowsAtTheTop_ScrollsTheRowsUnderThem_AndKeepsThemInTheScrollback()
    {
        using var canvas = new CellCanvas(3, 4) { ScrollbackLimit = 10, ScrollbackPinnedRows = 1, ScrollbackPinnedAtTop = true };
        var output = new TextTerminal(canvas) { MarginTop = 1 };
        canvas.Write(0, 0, ">");

        output.WriteLine("aaa");
        output.WriteLine("bbb");
        output.WriteLine("ccc");
        output.WriteLine("ddd");

        Assert.Equal([">  ", "ccc", "ddd", "   "], Rows(canvas));
        Assert.Equal(2, canvas.ScrollbackCount);
    }

    [Fact]
    public void CopyFrame_ScrolledBackWithPinnedRowsAtTheTop_ShowsTheScrollbackUnderThem_AndKeepsTheCursorInThem()
    {
        using var canvas = new CellCanvas(3, 4) { ScrollbackLimit = 10, ScrollbackPinnedRows = 1, ScrollbackPinnedAtTop = true };
        var output = new TextTerminal(canvas) { MarginTop = 1 };
        var input = new TextTerminal(canvas) { MarginBottom = int.MaxValue };
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        output.WriteLine("ccc");
        output.WriteLine("ddd");
        input.Write("> ");
        canvas.Present();

        canvas.ScrollbackOffset = 2;
        var grid = new CellGrid(1, 1);
        var frame = canvas.CopyFrame(grid);

        Assert.Equal([">", "aaa", "bbb", "ccc"], ViewRows(grid));
        Assert.Equal((2, 0, true), (frame.CursorColumn, frame.CursorRow, frame.CursorVisible));
    }

    [Fact]
    public void CopyFrame_ScrolledBackWithPinnedRowsAtTheTop_MovesACursorInTheRowsUnderThem_AndHidesItBelowTheView()
    {
        using var canvas = new CellCanvas(3, 5) { ScrollbackLimit = 10, ScrollbackPinnedRows = 1, ScrollbackPinnedAtTop = true };
        var output = new TextTerminal(canvas) { MarginTop = 1 };
        foreach (var line in (string[])["aaa", "bbb", "ccc", "ddd", "eee"])
        {
            output.WriteLine(line);
        }

        output.SetCursorPosition(0, 3);
        output.Write("x");
        canvas.Present();

        canvas.ScrollbackOffset = 1;
        var near = canvas.CopyFrame(new CellGrid(1, 1));
        canvas.ScrollbackOffset = 2;
        var far = canvas.CopyFrame(new CellGrid(1, 1));

        Assert.Equal((1, 4, true), (near.CursorColumn, near.CursorRow, near.CursorVisible));
        Assert.False(far.CursorVisible);
    }

    [Fact]
    public void Resize_WithPinnedRowsAtTheTop_KeepsThemThere_AndMovesTheTopRowsUnderThemIntoTheScrollback()
    {
        using var canvas = new CellCanvas(3, 6) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2, ScrollbackPinnedAtTop = true };
        var output = new TextTerminal(canvas) { MarginTop = 2 };
        canvas.Write(0, 0, ">");
        canvas.Write(0, 1, "---");
        output.WriteLine("aaa");
        output.WriteLine("bbb");
        output.WriteLine("ccc");

        canvas.Resize(3, 4);
        output.Write("d");

        Assert.Equal([">  ", "---", "ccc", "d  "], Rows(canvas));
        Assert.Equal(2, canvas.ScrollbackCount);

        canvas.Resize(3, 6);

        Assert.Equal([">  ", "---", "ccc", "d  ", "   ", "   "], Rows(canvas));
    }

    [Fact]
    public void Resize_LowerThanPinnedRowsAtTheTop_AndHigherAgain_PutsTheLineKeptAsideUnderThem_NotInThem()
    {
        using var canvas = new CellCanvas(5, 6) { ScrollbackLimit = 10, ScrollbackPinnedRows = 2, ScrollbackPinnedAtTop = true };
        var output = new TextTerminal(canvas) { MarginTop = 2 };
        canvas.Write(0, 0, ">");
        canvas.Write(0, 1, "---");
        output.WriteLine("aaa");
        output.Write("bb");

        canvas.Resize(5, 1);
        canvas.Resize(5, 6);
        canvas.Write(0, 1, "---");
        output.Write("X");

        Assert.Equal([">    ", "---  ", "bbX  ", "     ", "     ", "     "], Rows(canvas));
    }

    [Fact]
    public void Scroll_UnderPinnedRowsAtTheTop_ButNotRightUnderThem_KeepsNoRows()
    {
        using var canvas = new CellCanvas(3, 4) { ScrollbackLimit = 10, ScrollbackPinnedRows = 1, ScrollbackPinnedAtTop = true };
        canvas.Write(0, 2, "aaa");

        canvas.Scroll(new CellRect(0, 2, 3, 2), 0, -1);
        canvas.Scroll(new CellRect(0, 0, 3, 4), 0, -1);

        Assert.Equal(0, ScrollbackAfterPresent(canvas));
    }

    private static int ScrollbackAfterPresent(CellCanvas canvas)
    {
        canvas.Present();
        return canvas.ScrollbackCount;
    }

    private static string[] Rows(CellCanvas canvas)
    {
        canvas.Present();
        var rows = new string[canvas.Rows];
        for (var y = 0; y < canvas.Rows; y++)
        {
            var chars = new char[canvas.Columns];
            for (var x = 0; x < chars.Length; x++)
            {
                var rune = canvas.GetCell(x, y).Rune.Value;
                chars[x] = rune == 0 ? ' ' : (char)rune;
            }

            rows[y] = new string(chars);
        }

        return rows;
    }

    // The rows of the scrollback, oldest first (as many as the rows above the pinned rows can show).
    private static string[] Scrollback(CellCanvas canvas)
    {
        canvas.Present();
        var count = canvas.ScrollbackCount;
        canvas.ScrollbackOffset = count;
        var grid = new CellGrid(1, 1);
        canvas.CopyFrame(grid);
        canvas.ScrollbackOffset = 0;
        return ViewRows(grid)[..count];
    }

    private static string[] ViewRows(CellGrid grid)
    {
        var rows = new string[grid.Rows];
        for (var y = 0; y < grid.Rows; y++)
        {
            var chars = new char[grid.Columns];
            for (var x = 0; x < chars.Length; x++)
            {
                var rune = grid[x, y].Rune.Value;
                chars[x] = rune == 0 ? ' ' : (char)rune;
            }

            rows[y] = new string(chars).TrimEnd();
        }

        return rows;
    }
}
