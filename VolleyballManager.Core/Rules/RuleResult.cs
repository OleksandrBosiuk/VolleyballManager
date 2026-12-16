namespace VolleyballManager.Core.Rules;

/// <summary>
/// Result of a rule check: a list of errors (empty = everything is fine)
/// and a success message.
/// </summary>
public class RuleResult
{
    public List<string> Errors { get; } = new();
    public string Message { get; set; } = string.Empty;

    public bool IsValid => Errors.Count == 0;

    public static RuleResult Ok(string message = "") => new() { Message = message };

    public static RuleResult Fail(string error)
    {
        var result = new RuleResult();
        result.Errors.Add(error);
        return result;
    }

    public void AddErrorIf(bool condition, string error)
    {
        if (condition)
        {
            Errors.Add(error);
        }
    }

    public override string ToString() =>
        IsValid ? Message : string.Join(Environment.NewLine, Errors);
}
