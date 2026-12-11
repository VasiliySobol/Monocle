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
        // Act
        var sanitized = NamingPatternService.Sanitize(pattern);

        // Assert
        Assert.Equal(expected, sanitized);
    }

    [Theory]
    [InlineData("YYYY.MM", "2026.04 Газ.pdf")]
    [InlineData("MM-YYYY", "04-2026 Газ.pdf")]
    [InlineData("YYYY", "2026 Газ.pdf")]
    [InlineData("YYYYY.M", "2026 Газ.pdf")]
    public void Apply_ReplacesTokensWithPeriod(string pattern, string expected)
    {
        // Act
        var name = NamingPatternService.Apply(pattern, "Газ.pdf", Period, FallbackPeriod);

        // Assert
        Assert.Equal(expected, name);
    }

    [Fact]
    public void Apply_NoPeriod_UsesFallbackPeriod()
    {
        // Act
        var name = NamingPatternService.Apply("YYYY.MM", "Газ.pdf", null, FallbackPeriod);

        // Assert
        Assert.Equal("2025.12 Газ.pdf", name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ._-")]
    public void Apply_EmptyDatePart_ReturnsBaseName(string pattern)
    {
        // Act
        var name = NamingPatternService.Apply(pattern, "Газ.pdf", Period, FallbackPeriod);

        // Assert
        Assert.Equal("Газ.pdf", name);
    }

    [Fact]
    public void GetSubfolderName_Tokens_UsesPeriod()
    {
        // Act
        var subfolderName = NamingPatternService.GetSubfolderName("YYYY.MM", Period, FallbackPeriod);

        // Assert
        Assert.Equal("2026.04 Квітень", subfolderName);
    }

    [Fact]
    public void GetSubfolderName_NoPeriod_UsesFallbackPeriod()
    {
        // Act
        var subfolderName = NamingPatternService.GetSubfolderName("YYYY.MM", null, FallbackPeriod);

        // Assert
        Assert.Equal("2025.12 Грудень", subfolderName);
    }

    [Fact]
    public void GetSubfolderName_LiteralYearAndMonth_WinOverPeriod()
    {
        // Act
        var subfolderName = NamingPatternService.GetSubfolderName("2024.11", Period, FallbackPeriod);

        // Assert
        Assert.Equal("2024.11 Листопад", subfolderName);
    }

    [Fact]
    public void GetSubfolderName_TokenPresent_LiteralIsIgnoredForThatPart()
    {
        // Act
        var subfolderName = NamingPatternService.GetSubfolderName("YYYY 05", Period, FallbackPeriod);

        // Assert
        Assert.Equal("2026.05 Травень", subfolderName);
    }
}
