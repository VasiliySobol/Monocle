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
        Assert.Equal(expected, ServiceRecognitionService.Recognize(text));
    }

    [Fact]
    public void Recognize_IgnoresCase()
    {
        Assert.Equal("Вивіз сміття", ServiceRecognitionService.Recognize("за вивіз сміття"));
    }

    [Fact]
    public void Recognize_SeveralKeys_FirstKeyInListWins()
    {
        var text = "КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ) За воду та каналізацію";

        Assert.Equal("Абонентське обслуговування Дніпроводоканал", ServiceRecognitionService.Recognize(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Оплата за інтернет")]
    public void Recognize_UnknownText_ReturnsNull(string text)
    {
        Assert.Null(ServiceRecognitionService.Recognize(text));
    }
}
