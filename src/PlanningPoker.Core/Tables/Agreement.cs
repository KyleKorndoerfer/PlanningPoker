namespace PlanningPoker.Core.Tables;

/// <summary>How closely the revealed cards agree.</summary>
public enum Agreement
{
    /// <summary>Nobody played a card that counts (no cards, or only "?").</summary>
    NoVotes,

    /// <summary>Every counted card is the same.</summary>
    Consensus,

    /// <summary>The counted cards are next to each other in the deck.</summary>
    Close,

    /// <summary>The counted cards are two or more steps apart in the deck.</summary>
    Wide,
}
