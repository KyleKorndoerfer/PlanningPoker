namespace PlanningPoker.Core.Avatars;

/// <summary>
/// Credit for a pack made by someone else, shown at the bottom of the avatar picker.
/// <see cref="Text"/> is required; the rest are optional. Links must be absolute http or https URLs.
/// </summary>
public sealed record PackAttribution(
    string Text,
    string? Author = null,
    Uri? AuthorUrl = null,
    string? License = null,
    Uri? LicenseUrl = null,
    Uri? SourceUrl = null);
