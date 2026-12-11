using Monocle.Services;

namespace Monocle.Tests.Services;

public class ServiceRecognitionServiceTests
{
    [Theory]
    [InlineData("Призначення: За електроенергію", "Електроенергія")]
    [InlineData("Отримувач: Нафтогаз України", "Газ")]
    [InlineData("Газорозпод.мер. Дніпро", "Газ (доставка)")]
    [InlineData("ОСББ 33 квартал, кв. 12", "Квартплата")]
    [InlineData("За опалення та гарячу воду", "Опалення та гаряча вода")]
    public void Recognize_KnownKey_ReturnsServiceName(string text, string expected)
    {
        // Act
        var serviceName = ServiceRecognitionService.Recognize(text);

        // Assert
        Assert.Equal(expected, serviceName);
    }

    [Fact]
    public void Recognize_IgnoresCase()
    {
        // Arrange
        var text = "за вивіз сміття";

        // Act
        var serviceName = ServiceRecognitionService.Recognize(text);

        // Assert
        Assert.Equal("Вивіз сміття", serviceName);
    }

    [Fact]
    public void Recognize_SeveralKeys_FirstKeyInListWins()
    {
        // Arrange
        var text = "КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ) За воду та каналізацію";

        // Act
        var serviceName = ServiceRecognitionService.Recognize(text);

        // Assert
        Assert.Equal("Абонентське обслуговування Дніпроводоканал", serviceName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Оплата за інтернет")]
    public void Recognize_UnknownText_ReturnsNull(string text)
    {
        // Act
        var serviceName = ServiceRecognitionService.Recognize(text);

        // Assert
        Assert.Null(serviceName);
    }
}
