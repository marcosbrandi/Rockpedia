using Microsoft.EntityFrameworkCore;
using Rockpedia.Application.Agents;
using Rockpedia.Domain.Ingestion;
using Rockpedia.Infrastructure.Persistence;

namespace Rockpedia.Infrastructure.Catalog;

public sealed class AgentDefinitionStore(CatalogDbContext dbContext)
    : IAgentDefinitionStore
{
    /// <summary>
    /// Seeds missing definitions from the repo-versioned Markdown files.
    /// Runs outside the audited unit of work (system seed, like the
    /// administered-catalog seeds) and never overwrites a definition an
    /// administrator has refined.
    /// </summary>
    public async Task EnsureSeededAsync(
        IReadOnlyList<AgentSeed> seeds, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var existingKeys = await dbContext.AgentDefinitions
            .Select(definition => definition.Key)
            .ToListAsync(cancellationToken);
        var missing = seeds
            .Where(seed => !existingKeys.Contains(seed.Key))
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        foreach (var seed in missing)
        {
            var definition = AgentDefinition.Create(
                seed.Key, seed.Name, seed.Target, now);
            dbContext.AgentDefinitions.Add(definition);
            dbContext.AgentDefinitionVersions.Add(
                AgentDefinitionVersion.Create(
                    definition.Id, versionNumber: 1, seed.MarkdownContent,
                    createdBy: "seed", changeNote: "Initial definition.",
                    now));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AgentDefinition>> ListAsync(
        CancellationToken cancellationToken) =>
        await dbContext.AgentDefinitions.AsNoTracking()
            .OrderBy(definition => definition.Name)
            .ThenBy(definition => definition.Id)
            .ToListAsync(cancellationToken);

    public Task<AgentDefinition?> FindByKeyAsync(
        string key, CancellationToken cancellationToken) =>
        dbContext.AgentDefinitions.FirstOrDefaultAsync(
            definition => definition.Key == key.Trim().ToLowerInvariant(),
            cancellationToken);

    public Task<AgentDefinitionVersion?> FindVersionAsync(
        Guid agentDefinitionId, int versionNumber,
        CancellationToken cancellationToken) =>
        dbContext.AgentDefinitionVersions.AsNoTracking().FirstOrDefaultAsync(
            version => version.AgentDefinitionId == agentDefinitionId &&
                       version.VersionNumber == versionNumber,
            cancellationToken);

    public async Task<IReadOnlyList<AgentDefinitionVersion>> ListVersionsAsync(
        Guid agentDefinitionId, CancellationToken cancellationToken) =>
        await dbContext.AgentDefinitionVersions.AsNoTracking()
            .Where(version => version.AgentDefinitionId == agentDefinitionId)
            .OrderBy(version => version.VersionNumber)
            .ToListAsync(cancellationToken);

    public void AddVersion(AgentDefinitionVersion version) =>
        dbContext.AgentDefinitionVersions.Add(version);
}
