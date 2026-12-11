using Core;

namespace Tests;

public class DanishDateTests
{
    [Fact]
    public void Half_past_eleven_UTC_on_31_December_is_already_New_Year_in_Denmark()
    {
        // Winter: Denmark is UTC+1
        Assert.Equal(new DateOnly(2027, 1, 1), DanishDate.From(new DateTime(2026, 12, 31, 23, 30, 0)));
    }

    [Fact]
    public void Half_past_ten_UTC_on_29_September_is_already_30_September_in_Denmark()
    {
        // Summer time: Denmark is UTC+2
        Assert.Equal(new DateOnly(2026, 9, 30), DanishDate.From(new DateTime(2026, 9, 29, 22, 30, 0)));
    }

    [Fact]
    public void In_the_middle_of_the_day_UTC_and_Denmark_agree()
    {
        Assert.Equal(new DateOnly(2026, 12, 10), DanishDate.From(new DateTime(2026, 12, 10, 12, 0, 0)));
    }
}