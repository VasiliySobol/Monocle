using Monocle.Services;

namespace Monocle.Tests.Services;

public class UkrainianPluralServiceTests
{
    [Theory]
    [InlineData(1, "файл")]
    [InlineData(21, "файл")]
    [InlineData(101, "файл")]
    [InlineData(2, "файли")]
    [InlineData(4, "файли")]
    [InlineData(24, "файли")]
    [InlineData(0, "файлів")]
    [InlineData(5, "файлів")]
    [InlineData(20, "файлів")]
    [InlineData(100, "файлів")]
    public void GetForm_ReturnsFormAgreeingWithCount(int count, string expected)
    {
        // Act
        var form = UkrainianPluralService.GetForm(count, "файл", "файли", "файлів");

        // Assert
        Assert.Equal(expected, form);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(14)]
    [InlineData(112)]
    public void GetForm_ElevenToFourteen_ReturnsMany(int count)
    {
        // Act
        var form = UkrainianPluralService.GetForm(count, "файл", "файли", "файлів");

        // Assert
        Assert.Equal("файлів", form);
    }

    [Fact]
    public void GetForm_NegativeCount_Throws()
    {
        // Act
        var exception = Record.Exception(() => UkrainianPluralService.GetForm(-1, "файл", "файли", "файлів"));

        // Assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }
}
