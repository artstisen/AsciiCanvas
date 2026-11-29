namespace AsciiCanvas.Tests;

public class MousePressesTests
{
    [Fact]
    public void Press_InTheGrid_GivesTheProgramThePressTheMovesAndTheRelease()
    {
        var presses = new MousePresses();

        Assert.True(presses.Press(MouseButton.Left, onWindow: false));
        Assert.True(presses.Move(onWindow: true));
        Assert.True(presses.Release(MouseButton.Left));
        Assert.False(presses.Move(onWindow: true));
        Assert.True(presses.Move(onWindow: false));
    }

    [Fact]
    public void Press_OnTheWindow_GivesTheProgramNothing()
    {
        var presses = new MousePresses();

        Assert.False(presses.Press(MouseButton.Right, onWindow: true));
        Assert.False(presses.Move(onWindow: false));
        Assert.False(presses.Release(MouseButton.Right));
        Assert.True(presses.Move(onWindow: false));
    }

    [Fact]
    public void Release_OfAButtonPressedOnTheWindow_IsNotTheProgramsThoughAnotherIsPressedInTheGrid()
    {
        var presses = new MousePresses();

        presses.PressOnWindow(MouseButton.Left);
        Assert.True(presses.Press(MouseButton.Right, onWindow: false));

        Assert.False(presses.Release(MouseButton.Left));
        Assert.True(presses.Release(MouseButton.Right));
    }

    [Fact]
    public void Release_OfOneOfTwoButtons_KeepsTheOtherHeld()
    {
        var presses = new MousePresses();
        presses.Press(MouseButton.Left, onWindow: false);
        presses.Press(MouseButton.Right, onWindow: false);

        Assert.True(presses.Release(MouseButton.Right));

        Assert.Equal([MouseButton.Left], presses.HeldInGrid);
        Assert.True(presses.Move(onWindow: true));
    }

    [Fact]
    public void Sync_AReleaseThatNeverCame_EndsThePress()
    {
        var presses = new MousePresses();
        presses.PressOnWindow(MouseButton.Left);
        Assert.Empty(presses.Sync(_ => false));
        Assert.True(presses.Move(onWindow: false));

        presses.Press(MouseButton.Left, onWindow: false);
        presses.Press(MouseButton.Right, onWindow: false);
        Assert.Equal([MouseButton.Left], presses.Sync(button => button == MouseButton.Right));
        Assert.Equal([MouseButton.Right], presses.HeldInGrid);
        Assert.Empty(presses.Sync(button => button == MouseButton.Right));
    }
}
