namespace GameSvr.Scripting
{
    public sealed class CSharpRecipeProvider : IRecipeProvider
    {
        private readonly IReadOnlyDictionary<string, RecipeDefinition> _definitions;
        private readonly RecipeDefinition[] _all;

        public CSharpRecipeProvider(IReadOnlyDictionary<string, RecipeDefinition> definitions)
        {
            _definitions = definitions ?? new Dictionary<string, RecipeDefinition>(StringComparer.Ordinal);

            var list = new List<RecipeDefinition>();
            foreach (var kv in _definitions)
            {
                if (kv.Value != null)
                {
                    list.Add(kv.Value);
                }
            }

            _all = list.ToArray();
        }

        public IReadOnlyCollection<RecipeDefinition> GetAll() => _all;

        public Dictionary<string, IList<TMakeItem>> BuildMakeItemList()
        {
            var result = new Dictionary<string, IList<TMakeItem>>(StringComparer.OrdinalIgnoreCase);
            foreach (var definition in _all)
            {
                var outputItemName = definition?.OutputItemName?.Trim();
                if (definition == null || string.IsNullOrWhiteSpace(outputItemName))
                {
                    continue;
                }

                var items = new List<TMakeItem>();
                var recipeGold = definition.Gold > int.MaxValue ? int.MaxValue : (int)definition.Gold;
                var recipeChance = definition.Chance > 100 ? 100 : definition.Chance;
                var recipeAmount = definition.Amount <= 0 ? 1 : definition.Amount;
                var recipeTools = BuildTrimmedArray(definition.Tools);
                var requiredClasses = BuildTrimmedArray(definition.RequiredClass);
                var requiredFlags = BuildPositiveIntArray(definition.RequiredFlag);
                var requiredQuests = BuildPositiveIntArray(definition.RequiredQuest);
                foreach (var ingredient in definition.Ingredients)
                {
                    if (string.IsNullOrWhiteSpace(ingredient.ItemName))
                    {
                        continue;
                    }

                    items.Add(new TMakeItem
                    {
                        ItemName = ingredient.ItemName.Trim(),
                        ItemCount = ingredient.Count <= 0 ? 1 : ingredient.Count,
                        RequiredDura = ingredient.RequiredDura,
                        FailDisappear = ingredient.FailDisappear ? 1 : 0,
                        RecipeGold = recipeGold,
                        RecipeChance = recipeChance,
                        RecipeAmount = recipeAmount,
                        RecipeTools = recipeTools,
                        RequiredLevel = definition.RequiredLevel,
                        RequiredGender = string.IsNullOrWhiteSpace(definition.RequiredGender) ? null : definition.RequiredGender.Trim(),
                        RequiredClasses = requiredClasses,
                        RequiredFlags = requiredFlags,
                        RequiredQuests = requiredQuests
                    });
                }

                if (items.Count > 0)
                {
                    result[outputItemName] = items;
                }
            }

            return result;
        }

        public RecipeDefinition GetByKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            foreach (var candidate in EnumerateCandidateKeys(key))
            {
                if (!LogicKey.TryNormalize(candidate, out var normalizedKey))
                {
                    continue;
                }

                if (_definitions.TryGetValue(normalizedKey, out var definition))
                {
                    return definition;
                }
            }

            return null;
        }

        private static IEnumerable<string> EnumerateCandidateKeys(string key)
        {
            var value = (key ?? string.Empty).Trim().Replace('\\', '/');
            if (value.Length == 0)
            {
                yield break;
            }

            yield return value;

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
                yield return value;
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
                yield return value;
            }

            var recipeIndex = value.IndexOf("Recipe/", StringComparison.OrdinalIgnoreCase);
            if (recipeIndex >= 0)
            {
                yield return value.Substring(recipeIndex);
                yield break;
            }

            if (!value.StartsWith("Recipe/", StringComparison.OrdinalIgnoreCase))
            {
                yield return "Recipe/" + value;
            }
        }

        private static string[] BuildTrimmedArray(IEnumerable<string> values)
        {
            if (values == null)
            {
                return Array.Empty<string>();
            }

            var result = new List<string>();
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                var trimmed = value.Trim();
                if (!result.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                {
                    result.Add(trimmed);
                }
            }

            return result.Count == 0 ? Array.Empty<string>() : result.ToArray();
        }

        private static int[] BuildPositiveIntArray(IEnumerable<int> values)
        {
            if (values == null)
            {
                return Array.Empty<int>();
            }

            var result = new List<int>();
            foreach (var value in values)
            {
                if (value <= 0 || result.Contains(value))
                {
                    continue;
                }

                result.Add(value);
            }

            return result.Count == 0 ? Array.Empty<int>() : result.ToArray();
        }
    }
}
