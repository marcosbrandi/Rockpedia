using System.Security.Cryptography;
using System.Text;
using Rockpedia.Domain.Common;

namespace Rockpedia.Domain.Ingestion;

/// <summary>Catalog entity an ingestion agent researches (owner design
/// 2026-12-13: one agent per editor screen, starting with Artist).</summary>
public enum AgentTarget
{
    Artist,
    Person,
    Title,
    Song,
}

public static class AgentTargetExtensions
{
    public static string ToStorageValue(this AgentTarget target) => target switch
    {
        AgentTarget.Artist => "artist",
        AgentTarget.Person => "person",
        AgentTarget.Title => "title",
        AgentTarget.Song => "song",
        _ => throw new DomainException($"Unknown agent target '{target}'."),
    };

    public static AgentTarget ParseAgentTarget(string value) =>
        value.Trim().ToLowerInvariant() switch
        {
            "artist" => AgentTarget.Artist,
            "person" => AgentTarget.Person,
            "title" => AgentTarget.Title,
            "song" => AgentTarget.Song,
            _ => throw new DomainException(
                $"Unknown agent target '{value}'. Use 'artist', 'person', " +
                "'title' or 'song'."),
        };
}

/// <summary>
/// One ingestion agent definition (owner design 2026-12-13). The Markdown
/// definition — criteria plus prompt — is versioned in
/// <see cref="AgentDefinitionVersion"/> rows; this row carries identity,
/// target, active status and the current version number, which doubles
/// as the optimistic-concurrency token when an administrator saves a
/// refined definition. Executions will record the version they used.
/// </summary>
public sealed class AgentDefinition
{
    public const int KeyMaxLength = 100;
    public const int NameMaxLength = 200;

    private AgentDefinition()
    {
    }

    private AgentDefinition(
        string key, string name, AgentTarget target, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        Key = key;
        Name = name;
        Target = target;
        IsActive = true;
        CurrentVersion = 1;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    /// <summary>Stable slug, for example <c>artist-research</c>.</summary>
    public string Key { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public AgentTarget Target { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>Latest saved definition version; starts at 1 (the seed).</summary>
    public int CurrentVersion { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static AgentDefinition Create(
        string key, string name, AgentTarget target, DateTimeOffset now) =>
        new(NormalizeKey(key), NormalizeName(name), target, now);

    /// <summary>Advances the current version after a new definition
    /// version row is added. The caller checks the expected version
    /// first, so a stale editor cannot overwrite a newer refinement.</summary>
    public void AdvanceVersion(DateTimeOffset now)
    {
        CurrentVersion++;
        UpdatedAt = now;
    }

    public void Activate(DateTimeOffset now)
    {
        IsActive = true;
        UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAt = now;
    }

    private static string NormalizeKey(string key)
    {
        var value = Guard.RequiredText(key, "Agent key").ToLowerInvariant();
        if (value.Length > KeyMaxLength ||
            value.Any(c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')) ||
            value.StartsWith('-') || value.EndsWith('-'))
        {
            throw new DomainException(
                "Agent key must be a lowercase slug of letters, digits and " +
                $"hyphens, at most {KeyMaxLength} characters.");
        }

        return value;
    }

    private static string NormalizeName(string name)
    {
        var value = Guard.RequiredText(name, "Agent name");
        if (value.Length > NameMaxLength)
        {
            throw new DomainException(
                $"Agent name must be at most {NameMaxLength} characters.");
        }

        return value;
    }
}

/// <summary>
/// One immutable version of an agent's Markdown definition. Saving in the
/// Agents tab always creates a new version; history is never rewritten,
/// so a refinement can be compared against — or restored from — any
/// earlier version.
/// </summary>
public sealed class AgentDefinitionVersion
{
    public const int MarkdownMaxLength = 100_000;
    public const int CreatedByMaxLength = 200;
    public const int ChangeNoteMaxLength = 500;

    private AgentDefinitionVersion()
    {
    }

    private AgentDefinitionVersion(
        Guid agentDefinitionId,
        int versionNumber,
        string markdownContent,
        string createdBy,
        string? changeNote,
        DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        AgentDefinitionId = agentDefinitionId;
        VersionNumber = versionNumber;
        MarkdownContent = markdownContent;
        ContentHash = ComputeHash(markdownContent);
        CreatedBy = createdBy;
        ChangeNote = changeNote;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid AgentDefinitionId { get; private set; }

    public int VersionNumber { get; private set; }

    public string MarkdownContent { get; private set; } = string.Empty;

    /// <summary>SHA-256 of the Markdown content, lowercase hex.</summary>
    public string ContentHash { get; private set; } = string.Empty;

    public string CreatedBy { get; private set; } = string.Empty;

    public string? ChangeNote { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static AgentDefinitionVersion Create(
        Guid agentDefinitionId,
        int versionNumber,
        string markdownContent,
        string createdBy,
        string? changeNote,
        DateTimeOffset now)
    {
        Guard.RequiredId(agentDefinitionId, "Agent definition id");
        if (versionNumber < 1)
        {
            throw new DomainException("Agent definition version must be at least 1.");
        }

        return new AgentDefinitionVersion(
            agentDefinitionId,
            versionNumber,
            NormalizeMarkdown(markdownContent),
            NormalizeCreatedBy(createdBy),
            DescriptiveText.OptionalShortText(
                changeNote, "Change note", ChangeNoteMaxLength),
            now);
    }

    public static string ComputeHash(string markdownContent) =>
        Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes(markdownContent.Trim())));

    private static string NormalizeMarkdown(string markdownContent)
    {
        var value = Guard.RequiredText(markdownContent, "Agent definition Markdown");
        if (value.Length > MarkdownMaxLength)
        {
            throw new DomainException(
                $"Agent definition Markdown must be at most {MarkdownMaxLength} characters.");
        }

        return value;
    }

    private static string NormalizeCreatedBy(string createdBy)
    {
        var value = Guard.RequiredText(createdBy, "Created by");
        if (value.Length > CreatedByMaxLength)
        {
            throw new DomainException(
                $"Created by must be at most {CreatedByMaxLength} characters.");
        }

        return value;
    }
}
