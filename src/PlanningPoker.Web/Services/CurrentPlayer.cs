namespace PlanningPoker.Web.Services;

/// <summary>Cascaded to every page so components know who "you" are.</summary>
public sealed record CurrentPlayer(Guid Id);
