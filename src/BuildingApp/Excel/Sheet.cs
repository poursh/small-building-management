namespace BuildingApp.Excel;

/// <summary>A line along the top or the bottom of a cell.</summary>
/// <param name="Weight">The word of the file format, such as thin or medium.</param>
/// <param name="Colour">Six hexadecimal digits.</param>
public sealed record CellEdge(bool Above, string Weight, string Colour);

/// <summary>How a cell looks. Excel has no colours of the application's theme, so these are written out.</summary>
public sealed record CellStyle
{
    public int Size { get; init; } = 10;

    public bool Bold { get; init; }

    public string Colour { get; init; } = "0A1317";

    public string? Fill { get; init; }

    public CellEdge? Edge { get; init; }

    public bool Wrap { get; init; }

    /// <summary>The direction it is read in, which puts a minus before its number.</summary>
    public bool LeftToRight { get; init; }

    /// <summary>The number format of Excel; null for the general one.</summary>
    public string? Format { get; init; }
}

/// <summary>A cell with a text, a number or nothing.</summary>
public sealed record Cell(CellStyle Style, string? Text = null, decimal? Number = null);

/// <summary>One sheet, read from right to left and printed one A4 page wide.</summary>
/// <param name="Name">At most 31 characters, without \ / ? * [ ] and :</param>
/// <param name="Widths">The width of each column in digits of the normal font.</param>
public sealed record Sheet(string Name, IReadOnlyList<int> Widths, IReadOnlyList<IReadOnlyList<Cell>> Rows)
{
    /// <summary>How many columns stay in view while the others are scrolled.</summary>
    public int FixedColumns { get; init; }

    /// <summary>The index of the row that begins a new page on paper.</summary>
    public int? NewPageAt { get; init; }
}
