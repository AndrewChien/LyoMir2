using SystemModule;

namespace GameSvr.Scripting
{
    internal class CSharpDropRuntimeItem : TMonItem
    {
        private readonly Func<DropAttemptContext, bool>[] _conditions;

        public string DropTableKey { get; }
        public DropEntryDefinition Entry { get; }
        public int RuntimeWeight => Math.Max(1, Entry?.Weight ?? 1);
        public int RuntimeItemCount => Math.Max(1, Entry?.Count ?? Count);

        public CSharpDropRuntimeItem(
            string dropTableKey,
            DropEntryDefinition entry,
            IReadOnlyList<Func<DropAttemptContext, bool>> conditions)
        {
            DropTableKey = dropTableKey ?? string.Empty;
            Entry = entry;
            _conditions = conditions == null || conditions.Count == 0
                ? Array.Empty<Func<DropAttemptContext, bool>>()
                : conditions.Where(condition => condition != null).ToArray();
        }

        public bool ShouldAttempt(TBaseObject monster)
        {
            if (_conditions.Length == 0)
            {
                return true;
            }

            var context = new DropAttemptContext(
                BuildSource(monster),
                null,
                monster,
                DropTableKey,
                Entry);

            for (var i = 0; i < _conditions.Length; i++)
            {
                try
                {
                    if (!_conditions[i](context))
                    {
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    M2Share.MainOutMessage("[CSharpScripts] Drop condition failed: "
                        + DropTableKey
                        + "/"
                        + (ItemName ?? string.Empty)
                        + " "
                        + ex.Message);
                    return false;
                }
            }

            return true;
        }

        private string BuildSource(TBaseObject monster)
        {
            return "monster:" + (monster?.m_sCharName ?? string.Empty) + "/" + (ItemName ?? string.Empty);
        }
    }
}
