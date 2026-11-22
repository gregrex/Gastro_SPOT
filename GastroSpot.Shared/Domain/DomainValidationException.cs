namespace GastroSpot.Shared.Domain;

public sealed class DomainValidationException : InvalidOperationException
{
    public DomainValidationException(string ruleCode, string message) : base(message)
    {
        RuleCode = ruleCode;
    }

    public string RuleCode { get; }
}
