using System.IO;
using System.Text;
using Monocle.Models;
using Monocle.Services;
using Monocle.Tests.TestUtilities;

namespace Monocle.Tests.Services;

public sealed class ServiceRuleFileServiceTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    private string FilePath => _temp.Combine("services.json");

    private static void AssertSameRules(IEnumerable<ServiceRule> expected, IEnumerable<ServiceRule> actual)
    {
        Assert.Equal(expected.Select(rule => (rule.Name, string.Join("|", rule.Keys))), actual.Select(rule => (rule.Name, string.Join("|", rule.Keys))));
    }

    [Fact]
    public void Read_NoFile_ReturnsDefaultRules()
    {
        // Act
        var rules = ServiceRuleFileService.Read(FilePath);

        // Assert
        AssertSameRules(ServiceRecognitionService.DefaultRules, rules);
    }

    [Fact]
    public void Write_ThenRead_ReturnsSameRules()
    {
        // Arrange
        ServiceRule[] rules = [new() { Name = "Інтернет", Keys = ["Оплата за інтернет", "Воля"] }];

        // Act
        ServiceRuleFileService.Write(FilePath, rules);

        // Assert
        AssertSameRules(rules, ServiceRuleFileService.Read(FilePath));
    }

    [Fact]
    public void Write_MissingFolder_CreatesIt()
    {
        // Arrange
        var nestedPath = _temp.Combine("Monocle", "services.json");
        ServiceRule[] rules = [new() { Name = "Газ", Keys = ["Нафтогаз"] }];

        // Act
        ServiceRuleFileService.Write(nestedPath, rules);

        // Assert
        AssertSameRules(rules, ServiceRuleFileService.Read(nestedPath));
    }

    [Fact]
    public void Write_KeepsFileReadableByHand()
    {
        // Arrange
        ServiceRule[] rules = [new() { Name = "Газ", Keys = ["Нафтогаз"] }];

        // Act
        ServiceRuleFileService.Write(FilePath, rules);

        // Assert: the same JSON as the Electron version writes, Cyrillic unescaped
        Assert.Equal("[\n  {\n    \"name\": \"Газ\",\n    \"keys\": [\n      \"Нафтогаз\"\n    ]\n  }\n]\n", File.ReadAllText(FilePath));
    }

    [Fact]
    public void Read_FileWithByteOrderMark_ReadsIt()
    {
        // Arrange
        File.WriteAllText(FilePath, "[{\"name\": \"Газ\", \"keys\": [\"Нафтогаз\"]}]", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        // Act
        var rules = ServiceRuleFileService.Read(FilePath);

        // Assert
        AssertSameRules([new() { Name = "Газ", Keys = ["Нафтогаз"] }], rules);
    }

    [Fact]
    public void Read_InvalidJson_ThrowsWithPath()
    {
        // Arrange
        File.WriteAllText(FilePath, "[{\"name\": \"Газ\",}]");

        // Act
        var exception = Assert.Throws<InvalidDataException>(() => ServiceRuleFileService.Read(FilePath));

        // Assert
        Assert.StartsWith(FilePath, exception.Message);
    }

    [Theory]
    [InlineData("{\"name\": \"Газ\", \"keys\": [\"Нафтогаз\"]}", "Expected a list")]
    [InlineData("[{\"keys\": [\"Нафтогаз\"]}]", "Service 1")]
    [InlineData("[{\"name\": \"Газ\", \"keys\": [\"Нафтогаз\"]}, {\"name\": \" \", \"keys\": [\"Вода\"]}]", "Service 2")]
    [InlineData("[{\"name\": \"Газ\"}]", "Service 1")]
    [InlineData("[{\"name\": \"Газ\", \"keys\": [\"Нафтогаз\", 5]}]", "Service 1")]
    [InlineData("[\"Газ\"]", "Service 1")]
    public void Read_WrongStructure_ThrowsNamingProblem(string json, string expected)
    {
        // Arrange
        File.WriteAllText(FilePath, json);

        // Act
        var exception = Assert.Throws<InvalidDataException>(() => ServiceRuleFileService.Read(FilePath));

        // Assert
        Assert.Contains(expected, exception.Message);
    }

    [Fact]
    public void CreateIfMissing_NoFile_WritesDefaultRules()
    {
        // Act
        ServiceRuleFileService.CreateIfMissing(FilePath);

        // Assert
        Assert.True(File.Exists(FilePath));
        AssertSameRules(ServiceRecognitionService.DefaultRules, ServiceRuleFileService.Read(FilePath));
    }

    [Fact]
    public void CreateIfMissing_BrokenFile_KeepsItToBeFixed()
    {
        // Arrange
        File.WriteAllText(FilePath, "not json");

        // Act
        ServiceRuleFileService.CreateIfMissing(FilePath);

        // Assert
        Assert.Equal("not json", File.ReadAllText(FilePath));
    }
}
