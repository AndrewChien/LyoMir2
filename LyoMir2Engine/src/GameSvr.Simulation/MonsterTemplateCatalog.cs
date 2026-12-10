using System.Collections.Frozen;

namespace GameSvr.Simulation;

public sealed record MonsterTemplate(
    int Id,
    string Name,
    int Level,
    int BaseAttack,
    int BaseDefense,
    int ThinkIntervalMilliseconds,
    int MoveIntervalMilliseconds,
    int AttackIntervalMilliseconds,
    int ViewRange,
    int HomeRange);

public interface IMonsterTemplateCatalog
{
    int Count { get; }

    bool TryGet(int templateId, out MonsterTemplate template);

    MonsterTemplate GetRequired(int templateId);
}

/// <summary>
/// Startup-built immutable catalog. ECS entities store only TemplateId and share these cold records.
/// </summary>
public sealed class MonsterTemplateCatalog : IMonsterTemplateCatalog
{
    private static readonly FrozenDictionary<int, MonsterTemplate> EmptyTemplates =
        new Dictionary<int, MonsterTemplate>().ToFrozenDictionary();
    private readonly FrozenDictionary<int, MonsterTemplate> _templates;

    public MonsterTemplateCatalog(IEnumerable<MonsterTemplate> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);
        _templates = templates.ToFrozenDictionary(template => template.Id);
    }

    private MonsterTemplateCatalog(FrozenDictionary<int, MonsterTemplate> templates)
    {
        _templates = templates;
    }

    public static MonsterTemplateCatalog Empty { get; } = new(EmptyTemplates);

    public int Count => _templates.Count;

    public bool TryGet(int templateId, out MonsterTemplate template) =>
        _templates.TryGetValue(templateId, out template!);

    public MonsterTemplate GetRequired(int templateId) =>
        _templates.TryGetValue(templateId, out MonsterTemplate? template)
            ? template
            : throw new KeyNotFoundException($"Monster template {templateId} was not registered.");
}
