namespace PlanningPoker.Core.Avatars;

/// <summary>One picture in a pack. <see cref="File"/> is the image's file name inside the pack's folder.</summary>
public sealed record AvatarOption(string Id, string File);
