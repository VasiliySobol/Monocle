using Monocle.Services;

namespace Monocle.Tests.Services;

public class NamingPatternServiceTests
{
    private static readonly DateOnly Period = new(2026, 4, 1);
    private static readonly DateOnly FallbackPeriod = new(2025, 12, 1);

    [Theory]
    [InlineData("yyyy.mm", "YYYY.MM")]
    [InlineData("YYYY-MM_abc!", "YYYY-MM_")]
    [InlineData("Квітень 2026", " 2026")]
    [InlineData("", "")]
    public void Sanitize_KeepsOnlyTokensDigitsAndSeparators(string pattern, string expected)
    {
        Assert.Equal(expected, NamingPatternService.Sanitize(pattern));
    }

    [Theory]
    [InlineData("YYYY.MM", "2026.04 Газ.pdf")]
    [InlineData("MM-YYYY", "04-2026 Газ.pdf")]
    [InlineData("YYYY", "2026 Газ.pdf")]
    [InlineData("YYYYY.M", "2026 Газ.pdf")]
    public void Apply_ReplacesTokensWithPeriod(string pattern, string expected)
    {
        Assert.Equal(expected, NamingPatternService.Apply(pattern, "Газ.pdf", Period, FallbackPeriod));
    }

    [Fact]
    public void Apply_NoPeriod_UsesFallbackPeriod()
    {
        Assert.Equal("2025.12 Газ.pdf", NamingPatternService.Apply("YYYY.MM", "Газ.pdf", null, FallbackPeriod));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ._-")]
    public void Apply_EmptyDatePart_ReturnsBaseName(string pattern)
    {
        Assert.Equal("Газ.pdf", NamingPatternService.Apply(pattern, "Газ.pdf", Period, FallbackPeriod));
    }

    [Fact]
    public void GetSubfolderName_Tokens_UsesPeriod()
    {
        Assert.Equal("2026.04 Квітень", NamingPatternService.GetSubfolderName("YYYY.MM", Period, FallbackPeriod));
    }

    [Fact]
    public void GetSubfolderName_NoPeriod_UsesFallbackPeriod()
    {
        Assert.Equal("2025.12 Грудень", NamingPatternService.GetSubfolderName("YYYY.MM", null, FallbackPeriod));
    }

    [Fact]
    public void GetSubfolderName_LiteralYearAndMonth_WinOverPeriod()
    {
        Assert.Equal("2024.11 Листопад", NamingPatternService.GetSubfolderName("2024.11", Period, FallbackPeriod));
    }

    [Fact]
    public void GetSubfolderName_TokenPresent_LiteralIsIgnoredForThatPart()
    {
        Assert.Equal("2026.05 Травень", NamingPatternService.GetSubfolderName("YYYY 05", Period, FallbackPeriod));
    }
}
