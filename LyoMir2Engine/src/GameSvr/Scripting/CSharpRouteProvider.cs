namespace GameSvr.Scripting
{
    public sealed class CSharpRouteProvider : IRouteProvider
    {
        private readonly IReadOnlyDictionary<string, RouteDefinition> _definitions;
        private readonly RouteDefinition[] _all;

        public CSharpRouteProvider(IReadOnlyDictionary<string, RouteDefinition> definitions)
        {
            _definitions = definitions ?? new Dictionary<string, RouteDefinition>(StringComparer.Ordinal);

            var list = new List<RouteDefinition>();
            foreach (var kv in _definitions)
            {
                if (kv.Value != null)
                {
                    list.Add(kv.Value);
                }
            }

            _all = list.ToArray();
        }

        public IReadOnlyCollection<RouteDefinition> GetAll() => _all;

        public RouteDefinition GetByKey(string key)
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

            var routesIndex = value.IndexOf("Routes/", StringComparison.OrdinalIgnoreCase);
            if (routesIndex >= 0)
            {
                yield return value.Substring(routesIndex);
                yield break;
            }

            if (!value.StartsWith("Routes/", StringComparison.OrdinalIgnoreCase))
            {
                yield return "Routes/" + value;
            }
        }
    }
}
