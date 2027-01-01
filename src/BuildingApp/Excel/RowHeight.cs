using System.Globalization;
using System.Text;

namespace BuildingApp.Excel;

/// <summary>
/// The height of a row in points. The automatic one of Excel cuts the tails of Persian letters, and lines of
/// wrapped cells. The widths of the letters are those of Tahoma, rounded up, so that a text can get a line too
/// many and never one too few.
/// </summary>
internal static class RowHeight
{
    /// <summary>The highest row of Excel, which has room for 24 lines. What is below is cut off, in the cell only.</summary>
    public const double Highest = 409;

    private const double Line = 1.65;
    private const double OnlyLine = 1.8;
    private const int NormalSize = 10;

    // Excel does not fit a text in exactly the same way on every screen.
    private const double Usable = 0.95;
    private const double Bold = 1.15;

    // In pixels at the normal size. A letter that is joined to the next one is narrower than one at an end.
    private const double Unknown = 25;
    private static readonly Dictionary<Rune, double> Ends = Table(
        (18, "سشصض%"), (13.5, "ئبپتثيیفقکگ@WmMw"), (10.5, "جچحخطظعغكلمنه~^<>=+#&QODHNGUR"),
        (8.5, "ةABCEFKLPSTVXYZJ?؟«»{}|\\/_*$`"), (7.7, "دذوؤ0123456789۰۱۲۳۴۵۶۷۸۹abcdeghknopqsuvxyz"),
        (6, "رزژءاآأإ!\"'()[],-.:;،؛٫٬Ifijlrt·"), (4.5, " "), (0, "\u200C\u200D\u200E\u200F"));
    private static readonly Dictionary<Rune, double> Joined = Table(
        (14.5, "سش"), (12, "صض"), (10.5, "طظ"), (9.5, "جچحخه"), (8.5, "عغفقکكگم"), (5, "ئبپتثيیلن"));

    /// <param name="widths">The widths of the columns in digits of the normal font.</param>
    public static double Of(IReadOnlyList<Cell> row, IReadOnlyList<int> widths) => Math.Min(Highest,
        row.Select((cell, column) => cell.Style.Size
                * (OnlyLine + Line * ((cell.Style.Wrap && cell.Text is { } text ? Lines(text, cell.Style, widths[column]) : 1) - 1)))
            .Append(NormalSize * OnlyLine).Max());

    // A word goes to the next line when it does not fit, and one that is longer than a line goes on in the next.
    private static int Lines(string text, CellStyle style, int width)
    {
        var room = width * XlsxWriter.DigitWidth * Usable / (style.Bold ? Bold : 1) * NormalSize / style.Size;
        var lines = 0;
        foreach (var part in text.Split('\n'))
        {
            lines++;
            var used = 0.0;
            foreach (var (index, word) in part.Split(' ').Index())
            {
                var runes = word.EnumerateRunes().ToList();
                var length = runes.Select((rune, at) => WidthOf(rune, at + 1 < runes.Count ? runes[at + 1] : null)).Sum();
                used += index == 0 ? 0 : Ends[new(' ')];
                if (used + length <= room)
                {
                    used += length;
                    continue;
                }

                if (used > 0)
                {
                    lines++;
                    used = 0;
                }

                if (length <= room)
                {
                    used = length;
                    continue;
                }

                for (var at = 0; at < runes.Count; at++)
                {
                    // Where it is cut, a letter is at an end. After a sign such as a hyphen, Excel can also leave the rest
                    // of the line empty, when what comes up to the next sign does not fit in it.
                    var next = at > 0 && IsSign(runes[at - 1])
                        ? runes.Skip(at).TakeWhile((_, more) => more == 0 || !IsSign(runes[at + more - 1])).Sum(rune => WidthOf(rune, null))
                        : WidthOf(runes[at], null);
                    if (used > 0 && used + next > room)
                    {
                        lines++;
                        used = 0;
                    }

                    used += WidthOf(runes[at], null);
                }
            }
        }

        return lines;
    }

    private static double WidthOf(Rune rune, Rune? next) =>
        next is { } after && Joined.TryGetValue(rune, out var joined) && Ends.ContainsKey(after) && IsPersian(after) ? joined
        : Ends.TryGetValue(rune, out var end) ? end
        : Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark ? 0
        : Unknown;

    private static bool IsSign(Rune rune) => Rune.IsPunctuation(rune) || Rune.IsSymbol(rune);

    private static bool IsPersian(Rune rune) => Rune.IsLetter(rune) && rune.Value is > 0x0621 and < 0x0700;

    private static Dictionary<Rune, double> Table(params (double Width, string Letters)[] groups) => groups
        .SelectMany(group => group.Letters.EnumerateRunes().Select(letter => (letter, group.Width)))
        .ToDictionary(pair => pair.letter, pair => pair.Width);
}
