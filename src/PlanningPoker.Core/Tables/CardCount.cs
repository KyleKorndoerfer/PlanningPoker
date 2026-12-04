using PlanningPoker.Core.Decks;

namespace PlanningPoker.Core.Tables;

/// <summary>How many players played a given card. Drawn as a chip stack on the felt.</summary>
public sealed record CardCount(Card Card, int Count);
