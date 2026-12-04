namespace PlanningPoker.Core.Tables;

/// <summary>
/// Thrown when someone tries something the table's rules do not allow, such as playing
/// after the reveal or a non-dealer revealing. The message is safe to show to players.
/// </summary>
public sealed class TableRuleException : Exception
{
    public TableRuleException()
    {
    }

    public TableRuleException(string message)
        : base(message)
    {
    }

    public TableRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
