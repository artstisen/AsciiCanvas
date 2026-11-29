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
            Assert.Equal((1000, 600), size);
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
            Assert.Equal((1000, 600), size);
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

        Assert.Equal((1000, 600), _snap.End(990, 599.2, 10, 20));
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

        Assert.Equal((1000, 600), Change(size, 10, 20));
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

    // A change of the cells (and of what the frame takes), and the size of the window after it
    private (double Width, double Height) Change((double Width, double Height) size, double cellWidth, double cellHeight,
        double moreWidth = 0, double moreHeight = 0)
    {
        _snap.Begin(size.Width, size.Height);
        var now = (Width: size.Width + moreWidth, Height: size.Height + moreHeight);
        return _snap.End(now.Width, now.Height, cellWidth, cellHeight) ?? now;
    }
}
