using Monocle.Models;
using Monocle.Services;

namespace Monocle.Tests.Services;

public class UiTextServiceTests
{
    [Fact]
    public void For_BothLanguages_HaveSameKeys()
    {
        // Act
        var ukrainian = UiTextService.For(UiLanguage.Ukrainian);
        var english = UiTextService.For(UiLanguage.English);

        // Assert
        Assert.Equal(ukrainian.Keys.Order(), english.Keys.Order());
    }

    [Theory]
    [InlineData(UiLanguage.Ukrainian)]
    [InlineData(UiLanguage.English)]
    public void For_HasNoEmptyTexts(UiLanguage language)
    {
        // Act
        var texts = UiTextService.For(language);

        // Assert
        Assert.All(texts.Values, text => Assert.False(string.IsNullOrWhiteSpace(text)));
    }

    [Theory]
    [InlineData(UiLanguage.Ukrainian, 1, "1 файл")]
    [InlineData(UiLanguage.Ukrainian, 3, "3 файли")]
    [InlineData(UiLanguage.Ukrainian, 11, "11 файлів")]
    [InlineData(UiLanguage.English, 1, "1 file")]
    [InlineData(UiLanguage.English, 0, "0 files")]
    [InlineData(UiLanguage.English, 21, "21 files")]
    public void FormatFileCount_ReturnsCountWithAgreeingNoun(UiLanguage language, int count, string expected)
    {
        // Act
        var text = UiTextService.FormatFileCount(language, count);

        // Assert
        Assert.Equal(expected, text);
    }
}
