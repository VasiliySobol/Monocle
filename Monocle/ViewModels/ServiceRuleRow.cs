namespace Monocle.ViewModels;

// A service rule as the Services window edits it, keys on one line. The view model is not told about typing:
// the command manager asks the commands again after every key, and they read the rows then.
public class ServiceRuleRow
{
    public string Name { get; set; } = string.Empty;
    public string Keys { get; set; } = string.Empty;
}
