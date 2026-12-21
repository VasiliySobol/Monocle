using Monocle.Models;
using Monocle.Services;

namespace Monocle.Tests.Services;

public class ServiceRecognitionServiceTests
{
    private static readonly IReadOnlyList<ServiceRule> DefaultRules = ServiceRecognitionService.DefaultRules;

    // Local-provider rules of the kind users add; matching is tested on them, apart from the default list.
    private static readonly ServiceRule WaterServiceRule =
        new() { Name = "Абонентське обслуговування Дніпроводоканал", Keys = ["КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ)"] };
    private static readonly ServiceRule WaterRule = new() { Name = "Вода та каналізація", Keys = ["За воду та каналізацію"] };
    private static readonly ServiceRule WasteRule =
        new() { Name = "Вивіз сміття", Keys = ["За вивіз сміття", "КП ЖИЛСЕРВІС-5 ДМР (СМІТТЯ)"] };
    private static readonly ServiceRule[] LocalRules = [WaterServiceRule, WaterRule, WasteRule];

    [Theory]
    [InlineData("Призначення: За електроенергію", "Електроенергія")]
    [InlineData("Отримувач: Нафтогаз України", "Газ")]
    [InlineData("Газорозпод.мер. Дніпро", "Газ (доставка)")]
    [InlineData("Квартплата за грудень", "Квартплата")]
    [InlineData("За воду та каналізацію", "Вода та каналізація")]
    [InlineData("За опалення та гарячу воду", "Опалення та гаряча вода")]
    public void Recognize_DefaultKey_ReturnsServiceName(string text, string expected)
    {
        // Act
        var serviceName = ServiceRecognitionService.Recognize(text, DefaultRules);

        // Assert
        Assert.Equal(expected, serviceName);
    }

    [Fact]
    public void Recognize_IgnoresCase()
    {
        // Arrange
        var text = "за вивіз сміття";

        // Act
        var serviceName = ServiceRecognitionService.Recognize(text, DefaultRules);

        // Assert
        Assert.Equal("Вивіз сміття", serviceName);
    }

    [Theory]
    // A PDF wraps a long recipient name onto the next line
    [InlineData("Назва КП ДНІПРОВОДОКАНАЛ\n(ОБСЛУГОВУВАННЯ)", "Абонентське обслуговування Дніпроводоканал")]
    [InlineData("КП ЖИЛСЕРВІС-5 ДМР(СМІТТЯ)", "Вивіз сміття")]
    [InlineData("За   воду та каналізацію", "Вода та каналізація")]
    public void Recognize_KeyWithDifferentWhitespace_ReturnsServiceName(string text, string expected)
    {
        // Act
        var serviceName = ServiceRecognitionService.Recognize(text, LocalRules);

        // Assert
        Assert.Equal(expected, serviceName);
    }

    [Theory]
    [InlineData(true, "Абонентське обслуговування Дніпроводоканал")]
    [InlineData(false, "Вода та каналізація")]
    public void Recognize_SeveralKeys_FirstRuleInListWins(bool waterServiceFirst, string expected)
    {
        // Arrange
        var text = "КП ДНІПРОВОДОКАНАЛ(ОБСЛУГОВУВАННЯ) За воду та каналізацію";
        ServiceRule[] rules = waterServiceFirst ? [WaterServiceRule, WaterRule] : [WaterRule, WaterServiceRule];

        // Act
        var serviceName = ServiceRecognitionService.Recognize(text, rules);

        // Assert
        Assert.Equal(expected, serviceName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Оплата за інтернет")]
    public void Recognize_UnknownText_ReturnsNull(string text)
    {
        // Act
        var serviceName = ServiceRecognitionService.Recognize(text, DefaultRules);

        // Assert
        Assert.Null(serviceName);
    }

    [Fact]
    public void Recognize_GivenRules_UsesOnlyThem()
    {
        // Arrange
        ServiceRule[] rules = [new() { Name = "Інтернет", Keys = ["Оплата за інтернет"] }];

        // Act
        var serviceNames = new[] { "Оплата за  інтернет", "За електроенергію" }
            .Select(text => ServiceRecognitionService.Recognize(text, rules));

        // Assert
        Assert.Equal(["Інтернет", null], serviceNames);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n")]
    public void Recognize_BlankKey_MatchesNothing(string key)
    {
        // Arrange
        ServiceRule[] rules = [new() { Name = "Порожньо", Keys = [key] }];

        // Act
        var serviceName = ServiceRecognitionService.Recognize("За електроенергію", rules);

        // Assert
        Assert.Null(serviceName);
    }
}
