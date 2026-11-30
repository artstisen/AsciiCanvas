namespace AsciiCanvas.Core.Tests;

public sealed class GridSnapTests
{
    private readonly GridSnap _snap = new();

    [Fact]
    public void End_WithPartOfACellLeft_GivesTheSizeOfTheWholeCells()
    {
        Assert.True(_snap.Begin(1000, 640));

        Assert.Equal((990.5, 638.5), _snap.End(1000, 640, 11, 22));
    }

    [Fact]
    public void End_WithWholeCells_LeavesTheSize()
    {
        _snap.Begin(1000, 600);

        Assert.Null(_snap.End(1000, 600, 10, 20));
    }

    [Fact]
    public void End_BackAndForth_ComesBackToTheSameSizes()
    {
        (double Width, double Height) size = (1000, 600);
        for (var i = 0; i < 20; i++)
        {
            size = Change(size, 11, 23);
            Assert.Equal((990.5, 598.5), size);
            size = Change(size, 10, 20);
            Assert.Equal((1000.5, 600.5), size);
        }
    }

    [Fact]
    public void End_WithAFramePutOnAndTakenOff_ComesBackToTheSameSizes()
    {
        (double Width, double Height) size = (1000, 600);
        for (var i = 0; i < 20; i++)
        {
            // (the frame of the system gone: what it took is given to the client area)
            size = Change(size, 11, 23, 16, 39);
            Assert.Equal((1012.5, 621.5), size);
            size = Change(size, 10, 20, -16, -39);
            Assert.Equal((1000.5, 600.5), size);
        }
    }

    [Fact]
    public void End_AfterAResizeByHand_MeasuresFromTheNewSize()
    {
        Change((1000, 600), 11, 23);

        Assert.Equal((700.5, 400.5), Change((705, 415), 10, 20));
    }

    [Fact]
    public void Begin_Twice_KeepsTheFirstSize()
    {
        Change((1000, 600), 11, 23);
        Assert.True(_snap.Begin(990.5, 598.5));
        Assert.False(_snap.Begin(1006.5, 637.5));

        // (measured from 1000 x 600 and the 16 x 39 of the frame)
        Assert.Equal((1012.5, 621.5), _snap.End(1006.5, 637.5, 11, 23));
    }

    [Fact]
    public void End_AfterASizeOtherByTheRoundingOfTheScreen_IsTheSameSize()
    {
        Change((1000, 600), 11, 23);
        _snap.Begin(990, 599.2);

        Assert.Equal((1000.5, 600.5), _snap.End(990, 599.2, 10, 20));
    }

    [Fact]
    public void End_WithoutBegin_OrCancelled_LeavesTheSize()
    {
        Assert.Null(_snap.End(1000, 640, 11, 22));

        _snap.Begin(1000, 640);
        _snap.Cancel();

        Assert.Null(_snap.End(1000, 640, 11, 22));
    }

    [Fact]
    public void Cancel_KeepsTheSizeRemembered()
    {
        var size = Change((1000, 600), 11, 23);
        _snap.Begin(1920, 1040);
        _snap.Cancel();

        Assert.Equal((1000.5, 600.5), Change(size, 10, 20));
    }

    [Fact]
    public void Forget_MeasuresFromTheSizeOfTheWindow()
    {
        var size = Change((1000, 600), 11, 23);
        _snap.Forget();

        Assert.Equal((990.5, 580.5), Change(size, 10, 20));
    }

    [Theory]
    [InlineData(5, 600, 10, 20)]
    [InlineData(1000, 5, 10, 20)]
    [InlineData(1000, 600, 0, 0)]
    public void End_WithoutRoomForACell_LeavesTheSize(double width, double height, double cellWidth, double cellHeight)
    {
        _snap.Begin(width, height);

        Assert.Null(_snap.End(width, height, cellWidth, cellHeight));
    }

    [Theory]
    [InlineData(double.NaN, 600, 10, 20)]
    [InlineData(1000, double.PositiveInfinity, 10, 20)]
    [InlineData(1000, 600, double.NaN, 20)]
    [InlineData(1000, 600, 10, double.PositiveInfinity)]
    [InlineData(1000, 600, 10, double.NaN)]
    public void End_WithoutFiniteSizes_LeavesTheSize(double width, double height, double cellWidth, double cellHeight)
    {
        _snap.Begin(width, height);

        Assert.Null(_snap.End(width, height, cellWidth, cellHeight));
    }

    [Fact]
    public void End_WithLessThanAPixelMissingForTheLastColumn_GivesTheSizeOfAllTheCells()
    {
        Change((1000, 600), 11, 23);
        _snap.Begin(990, 598);

        // (the size remembered has room for 100 columns and 30 rows: 999.2 would show 99)
        Assert.Equal((1000.5, 600.5), _snap.End(990, 598, 10, 20));
        _snap.Begin(999.2, 599.2);
        Assert.Equal((1000.5, 600.5), _snap.End(999.2, 599.2, 10, 20));
    }

    // A window gets whole pixels of the screen: at the scales of screens, changes of the font leave no part of a cell, and
    // the window does not get smaller with them
    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(1.75)]
    [InlineData(2)]
    [InlineData(2.25)]
    public void End_AtTheScalesOfScreens_LeavesNoPartOfACell(double scale)
    {
        var random = new Random(1);
        double Pixels(double size) => Math.Floor(size * scale) / scale;
        double Cell(double size) => Math.Ceiling(size * scale) / scale;
        for (var window = 0; window < 500; window++)
        {
            var snap = new GridSnap();
            var start = (Width: Pixels(600 + (random.NextDouble() * 1000)), Height: Pixels(400 + (random.NextDouble() * 600)));
            var size = start;
            for (var change = 0; change < 20; change++)
            {
                var (cellWidth, cellHeight) = (Cell(6 + (random.NextDouble() * 18)), Cell(12 + (random.NextDouble() * 30)));
                snap.Begin(size.Width, size.Height);
                if (snap.End(size.Width, size.Height, cellWidth, cellHeight) is { } target)
                {
                    size = (Pixels(target.Width), Pixels(target.Height));
                }

                var (columns, rows) = GridLayout.CountFor(size.Width, size.Height, cellWidth, cellHeight);
                Assert.InRange(size.Width - (columns * cellWidth), -0.01, 2.01);
                Assert.InRange(size.Height - (rows * cellHeight), -0.01, 2.01);
                Assert.InRange(size.Width, start.Width - cellWidth - 2, start.Width + 2);
                Assert.InRange(size.Height, start.Height - cellHeight - 2, start.Height + 2);
            }
        }
    }

    [Fact]
    public void AFrame_OfOtherColorsAlone_TakesTheSameRoom()
    {
        var box = new CellFrame();

        Assert.True(CellFrame.TakesSameRoom(box, box with { LineStyle = new CellStyle(CellColor.Red) }));
        Assert.True(CellFrame.TakesSameRoom(null, null));
        Assert.False(CellFrame.TakesSameRoom(box, null));
        Assert.False(CellFrame.TakesSameRoom(box, box with { Style = CellFrameStyle.Line }));
    }

    // A change of the cells (and of what the frame takes), and the size of the window after it
    private (double Width, double Height) Change((double Width, double Height) size, double cellWidth, double cellHeight,
        double moreWidth = 0, double moreHeight = 0)
    {
        _snap.Begin(size.Width, size.Height);
        var now = (Width: size.Width + moreWidth, Height: size.Height + moreHeight);
        return _snap.End(now.Width, now.Height, cellWidth, cellHeight) ?? now;
    }
}
