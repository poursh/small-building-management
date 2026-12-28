using BuildingApp.Domain;

namespace BuildingApp.Tests;

public class UnitRulesTests
{
    [Theory]
    [InlineData("3", "3")]
    [InlineData(" ۳ ", "3")]
    [InlineData("٣", "3")]
    [InlineData("\u200F۰۳", "3")]
    [InlineData("0", "0")]
    [InlineData("مغازه   شمالی", "مغازه شمالی")]
    [InlineData("\u064A\u0643", "\u06CC\u06A9")] // Arabic yeh and kaf are stored as the Persian ones.
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void A_typed_number_is_stored_in_one_spelling(string? typed, string stored) =>
        Assert.Equal(stored, UnitNumber.Normalize(typed));

    // Text that looks the same on the screen is the same number.
    [Theory]
    [InlineData("\u200C3\u200C", "3")]
    [InlineData("\u200B3", "3")]
    [InlineData("\uFEFF3", "3")]
    [InlineData("3\u00AD", "3")]
    [InlineData("1\u200B2", "12")]
    [InlineData("1\u200C2", "12")]
    [InlineData("1\u00AD2", "12")]
    [InlineData("\u200B 3 \u200B", "3")]
    [InlineData("\u200B", "")]
    [InlineData("\u200C \u200C", "")]
    [InlineData("\uFF11\uFF12", "12")] // Full-width digits.
    [InlineData("\uFF10\uFF13", "3")]
    [InlineData("1 2", "1 2")]
    [InlineData("1 \u200C 2", "1 2")]
    [InlineData("واحد\u200C 2", "واحد 2")]
    [InlineData("واحد \u200C\u200Cب", "واحد ب")]
    [InlineData("انب\u0640\u0640ار", "انبار")] // Tatweel only stretches a word.
    [InlineData("انب\u200Dار", "انبار")]
    [InlineData("\u0627\u0653ب", "\u0622ب")] // Alef and a separate maddah.
    [InlineData("\u0627\u200B\u0653ب", "\u0622ب")]
    [InlineData("مستو\u0649", "مستو\u06CC")] // Alef maksura looks like the Persian yeh.
    [InlineData("\u06CC\u0654", "\u0626")]
    [InlineData("\u064A\u0654", "\u0626")]
    [InlineData("\uFEF1", "\u06CC")] // A presentation form, as copied from a PDF.
    [InlineData("نیم\u200Cطبقه", "نیم\u200Cطبقه")] // A half-space inside a word is part of its spelling.
    [InlineData("نیم\u200C\u200Cطبقه", "نیم\u200Cطبقه")]
    public void Lookalike_text_is_stored_in_one_spelling(string typed, string stored) =>
        Assert.Equal(stored, UnitNumber.Normalize(typed));

    [Theory]
    [InlineData("نیم\u200Cطبقه", "نیمطبقه", true)]
    [InlineData("a1", "A1", true)]
    [InlineData("1 2", "12", false)]
    [InlineData("نیم طبقه", "نیم\u200Cطبقه", false)]
    public void Two_spellings_are_one_number_when_their_keys_match(string first, string second, bool same) =>
        Assert.Equal(same, UnitNumber.Key(UnitNumber.Normalize(first)) == UnitNumber.Key(UnitNumber.Normalize(second)));

    [Theory]
    [InlineData("پارکینگ")]
    [InlineData("نیم\u200Cطبقه")]
    [InlineData("مغازه ۲")]
    [InlineData("B-1")]
    [InlineData("۱/۲")]
    [InlineData("(الف)")]
    [InlineData("A.2 (b)")]
    [InlineData("ءآأإؤئابپتث")] // The whole alphabet, in three parts.
    [InlineData("جچحخدذرزژسشص")]
    [InlineData("ضطظعغفقکگلم")]
    [InlineData("ن و ه ة ی ي ك ى")]
    [InlineData("abcdefghijklm")]
    [InlineData("NOPQRSTUVWXYZ")]
    [InlineData("۰۱۲٣٤٥６７89")]
    public void An_ordinary_number_or_name_is_accepted(string typed) =>
        Assert.Equal(NumberProblem.None, UnitNumber.Check(UnitNumber.Normalize(typed)));

    // Each beside an ordinary digit, so that only the character itself can be the reason.
    [Theory]
    [InlineData(0x3164)] // Hangul filler.
    [InlineData(0x115F)] // Hangul choseong filler.
    [InlineData(0x2800)] // Blank braille pattern.
    [InlineData(0xE0100)] // Variation selector.
    [InlineData(0x180B)] // Mongolian variation selector.
    [InlineData(0x17B4)] // Khmer inherent vowel.
    [InlineData(0x0001)]
    [InlineData(0x034F)]
    [InlineData(0xFE0F)]
    [InlineData(0x2061)] // Invisible function application.
    [InlineData(0xFFFE)]
    [InlineData(0xD800)] // Half of a surrogate pair.
    [InlineData(0x064E)] // Arabic vowel marks and other diacritics.
    [InlineData(0x0651)]
    [InlineData(0x0654)]
    [InlineData(0x06C0)]
    [InlineData(0x00E9)] // A letter of another alphabet.
    [InlineData(0x0967)] // A digit of another script.
    [InlineData('_')]
    [InlineData('#')]
    [InlineData(0x2013)] // A dash that is not the hyphen.
    public void Any_other_character_is_refused(int character)
    {
        var text = character is >= 0xD800 and <= 0xDFFF
            ? ((char)character).ToString()
            : char.ConvertFromUtf32(character);

        foreach (var typed in new[] { text + "3", "3" + text })
        {
            Assert.Equal(NumberProblem.NotAllowed, UnitNumber.Check(UnitNumber.Normalize(typed)));
        }
    }

    [Theory]
    [InlineData("", NumberProblem.Missing)]
    [InlineData("-", NumberProblem.Missing)]
    [InlineData("( / )", NumberProblem.Missing)]
    [InlineData(".\u200C.", NumberProblem.Missing)]
    [InlineData("123456789012345678901", NumberProblem.TooLong)]
    [InlineData("A-ب", NumberProblem.Mixed)]
    [InlineData("ب-A", NumberProblem.Mixed)]
    [InlineData("بلوک A 1", NumberProblem.Mixed)]
    [InlineData("بلوک 1-A", NumberProblem.Mixed)]
    [InlineData("A 1 ب", NumberProblem.Mixed)]
    [InlineData("Bلوک", NumberProblem.Mixed)]
    public void A_number_needs_a_letter_or_digit_and_is_short(string typed, NumberProblem problem) =>
        Assert.Equal(problem, UnitNumber.Check(UnitNumber.Normalize(typed)));

    // A half-space is inside a word only between two letters.
    [Theory]
    [InlineData("(\u200Cالف\u200C)", "(الف)")]
    [InlineData("ب\u200C-\u200Cج", "ب-ج")]
    public void A_half_space_beside_a_sign_is_dropped(string typed, string stored) =>
        Assert.Equal(stored, UnitNumber.Normalize(typed));

    [Theory]
    [InlineData("1", "1")]
    [InlineData("۱٫۵", "1.5")]
    [InlineData("١٫٢٥", "1.25")]
    [InlineData("2.05", "2.05")]
    [InlineData(" .5 ", "0.5")]
    [InlineData("0.01", "0.01")]
    [InlineData("9999.99", "9999.99")]
    public void A_weight_is_read_exactly(string typed, string expected)
    {
        Assert.Equal(WeightProblem.None, UnitWeight.Read(typed, out var weight));
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), weight);
    }

    [Theory]
    [InlineData("", WeightProblem.Missing)]
    [InlineData(null, WeightProblem.Missing)]
    [InlineData("abc", WeightProblem.NotANumber)]
    [InlineData("1,5", WeightProblem.NotANumber)]
    [InlineData("1.2.3", WeightProblem.NotANumber)]
    [InlineData("1e3", WeightProblem.NotANumber)]
    [InlineData(".", WeightProblem.NotANumber)]
    [InlineData("0", WeightProblem.NotPositive)]
    [InlineData("۰٫۰۰", WeightProblem.NotPositive)]
    [InlineData("-1", WeightProblem.NotPositive)]
    [InlineData("\u2212۲", WeightProblem.NotPositive)]
    [InlineData("1.005", WeightProblem.TooPrecise)]
    [InlineData("1.500", WeightProblem.TooPrecise)]
    [InlineData("10000", WeightProblem.TooLarge)]
    [InlineData("99999999999999999999999999999999", WeightProblem.TooLarge)]
    public void A_wrong_weight_is_refused(string? typed, WeightProblem problem) =>
        Assert.Equal(problem, UnitWeight.Read(typed, out _));

    [Theory]
    [InlineData("1", "۱")]
    [InlineData("1.00", "۱")]
    [InlineData("1.50", "۱٫۵")]
    [InlineData("0.25", "۰٫۲۵")]
    public void A_weight_is_shown_in_Persian(string weight, string shown) => Assert.Equal(
        shown, UnitWeight.Format(decimal.Parse(weight, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Numbers_come_first_by_value_and_names_after_them_as_they_were_added()
    {
        (int Id, string Number)[] units =
            [(1, "مغازه"), (2, "10"), (3, "2"), (4, "انبار"), (5, "1"), (6, "12345678901234567890")];

        var ordered = UnitNumber.InOrder(units, unit => unit.Number, unit => unit.Id);

        Assert.Equal(["1", "2", "10", "12345678901234567890", "مغازه", "انبار"], ordered.Select(unit => unit.Number));
    }

    [Fact]
    public void Leftover_rials_follow_the_given_unit_order()
    {
        var weights = new Dictionary<int, decimal> { [1] = 1m, [2] = 1m, [3] = 1m };

        var split = ExpenseSplit.Shared(101, weights, [3, 1, 2]);

        Assert.Equal([34L, 33L, 34L], split.Shares.Select(share => share.Amount));
        Assert.Equal([33L, 33L, 34L], split.WithAmount(100, [3, 1, 2]).Shares.Select(share => share.Amount));
    }

    [Theory]
    [InlineData(new[] { 1, 2 })]
    [InlineData(new[] { 1, 2, 2 })]
    [InlineData(new[] { 1, 2, 4 })]
    public void The_unit_order_names_every_unit_of_the_split_once(int[] order)
    {
        var weights = new Dictionary<int, decimal> { [1] = 1m, [2] = 1m, [3] = 1m };

        Assert.Throws<ArgumentException>(() => ExpenseSplit.Shared(100, weights, order));
    }
}
