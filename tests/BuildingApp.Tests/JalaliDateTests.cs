using BuildingApp.Domain;

namespace BuildingApp.Tests;

public class JalaliDateTests
{
    [Fact]
    public void First_of_Azar_1405_is_22_November_2026_and_back()
    {
        Assert.Equal(new DateOnly(2026, 11, 22), new JalaliDate(1405, 9, 1).ToDateOnly());
        Assert.Equal(new JalaliDate(1405, 9, 1), JalaliDate.FromDateOnly(new DateOnly(2026, 11, 22)));
    }

    [Fact]
    public void The_leap_day_of_1403_is_accepted()
    {
        var leapDay = new JalaliDate(1403, 12, 30);

        Assert.Equal(leapDay, JalaliDate.FromDateOnly(leapDay.ToDateOnly()));
        Assert.True(JalaliDate.TryParse("1403/12/30", out var parsed));
        Assert.Equal(leapDay, parsed);
    }

    [Fact]
    public void The_30th_of_Esfand_1404_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JalaliDate(1404, 12, 30));
        Assert.False(JalaliDate.TryParse("1404/12/30", out var parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void The_last_day_of_Aban_and_the_first_of_Azar_are_in_their_own_months()
    {
        var endOfAban = JalaliDate.FromDateOnly(new DateOnly(2026, 11, 21));
        var startOfAzar = JalaliDate.FromDateOnly(new DateOnly(2026, 11, 22));

        Assert.Equal(new JalaliDate(1405, 8, 30), endOfAban);
        Assert.Equal(new JalaliMonth(1405, 8), endOfAban.YearMonth);
        Assert.Equal(new JalaliMonth(1405, 9), startOfAzar.YearMonth);
    }

    [Theory]
    [InlineData(1405, 8, "آبان ۱۴۰۵", 30)]
    [InlineData(1405, 1, "فروردین ۱۴۰۵", 31)]
    [InlineData(1403, 12, "اسفند ۱۴۰۳", 30)]
    [InlineData(1404, 12, "اسفند ۱۴۰۴", 29)]
    public void A_month_has_a_name_and_a_first_and_last_day(int year, int month, string text, int days)
    {
        var yearMonth = new JalaliMonth(year, month);

        Assert.Equal(text, yearMonth.ToString());
        Assert.Equal(new JalaliDate(year, month, 1), yearMonth.FirstDay);
        Assert.Equal(new JalaliDate(year, month, days), yearMonth.LastDay);
    }

    [Theory]
    [InlineData(1405, 0)]
    [InlineData(1405, 13)]
    [InlineData(0, 1)]
    public void A_month_that_does_not_exist_is_rejected(int year, int month)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JalaliMonth(year, month));
    }

    [Fact]
    public void A_date_is_shown_with_Persian_digits()
    {
        Assert.Equal("۱۴۰۵/۱۰/۰۶", new JalaliDate(1405, 10, 6).ToString());
    }

    [Theory]
    [InlineData("۱۴۰۵/۱۰/۰۶")]
    [InlineData("١٤٠٥/١٠/٠٦")]
    [InlineData("1405/10/06")]
    [InlineData(" 1405/10/6 ")]
    public void A_typed_date_accepts_Persian_Arabic_and_Latin_digits(string text)
    {
        Assert.True(JalaliDate.TryParse(text, out var date));
        Assert.Equal(new JalaliDate(1405, 10, 6), date);
    }

    [Theory]
    [InlineData("\u200E")]
    [InlineData("\u200F")]
    [InlineData("\u061C")]
    [InlineData("\u202A")]
    [InlineData("\u202B")]
    [InlineData("\u202C")]
    [InlineData("\u202D")]
    [InlineData("\u202E")]
    [InlineData("\u2066")]
    [InlineData("\u2067")]
    [InlineData("\u2068")]
    [InlineData("\u2069")]
    public void A_pasted_date_may_carry_direction_marks(string mark)
    {
        Assert.True(JalaliDate.TryParse($"{mark} ۱۴۰۵{mark}/۱۰/۰۶ {mark}", out var date));
        Assert.Equal(new JalaliDate(1405, 10, 6), date);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("امروز")]
    [InlineData("1405/10")]
    [InlineData("1405/10/06/1")]
    [InlineData("05/10/06")]
    [InlineData("1405/13/01")]
    [InlineData("1405/07/31")]
    [InlineData("1405/10/00")]
    [InlineData("1405/-1/06")]
    [InlineData("1405/1 0/06")]
    [InlineData("0000/01/01")]
    public void Text_that_is_not_a_date_is_rejected(string? text)
    {
        Assert.False(JalaliDate.TryParse(text, out _));
    }

    // Iran is 3 hours 30 minutes ahead of UTC, so its day starts at 20:30 UTC.
    [Theory]
    [InlineData("2026-11-21T20:29:59Z", 8, 30)]
    [InlineData("2026-11-21T20:30:00Z", 9, 1)]
    [InlineData("2026-11-21T23:59:59Z", 9, 1)]
    public void Today_is_the_date_in_Iran(string utcNow, int month, int day)
    {
        var clock = new FixedClock(DateTimeOffset.Parse(utcNow, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(new JalaliDate(1405, month, day), JalaliDate.Today(clock));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        // Like the container, which runs in UTC.
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
