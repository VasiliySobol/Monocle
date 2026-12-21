namespace Monocle.Models;

// A service and the receipt texts that identify it.
public class ServiceRule
{
    // The service part of the new file name.
    public string Name { get; init; } = string.Empty;

    // Any of them in the receipt text means this service.
    public IReadOnlyList<string> Keys { get; init; } = [];
}
