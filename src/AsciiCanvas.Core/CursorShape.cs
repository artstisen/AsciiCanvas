namespace AsciiCanvas;

/// <summary>The shape of the text cursor.</summary>
public enum CursorShape
{
    /// <summary>A filled cell.</summary>
    Block,

    /// <summary>A line along the bottom of the cell.</summary>
    Underline,

    /// <summary>A vertical line at the left of the cell.</summary>
    Bar,

    /// <summary>A vertical line at the left of the cell, twice as wide as <see cref="Bar"/>.</summary>
    ThickBar,
}
