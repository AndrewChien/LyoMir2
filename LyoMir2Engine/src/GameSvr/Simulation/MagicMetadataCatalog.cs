using System.Collections.Frozen;
using SystemModule;

namespace GameSvr
{
    internal sealed class MagicMetadataCatalog
    {
        private static readonly FrozenDictionary<ushort, TMagic> EmptyById =
            new Dictionary<ushort, TMagic>().ToFrozenDictionary();
        private static readonly FrozenDictionary<string, TMagic> EmptyByName =
            new Dictionary<string, TMagic>(StringComparer.OrdinalIgnoreCase)
                .ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

        public static readonly MagicMetadataCatalog Empty =
            new MagicMetadataCatalog(null, 0, EmptyById, EmptyByName, EmptyByName);

        private readonly IList<TMagic> _source;
        private readonly int _sourceVersion;
        private readonly FrozenDictionary<ushort, TMagic> _byId;
        private readonly FrozenDictionary<string, TMagic> _byName;
        private readonly FrozenDictionary<string, TMagic> _byNormalizedName;

        private MagicMetadataCatalog(
            IList<TMagic> source,
            int sourceVersion,
            FrozenDictionary<ushort, TMagic> byId,
            FrozenDictionary<string, TMagic> byName,
            FrozenDictionary<string, TMagic> byNormalizedName)
        {
            _source = source;
            _sourceVersion = sourceVersion;
            _byId = byId;
            _byName = byName;
            _byNormalizedName = byNormalizedName;
        }

        public int Count => _byId.Count;

        public bool IsCurrent(IList<TMagic> source)
        {
            return ReferenceEquals(_source, source) &&
                   source is MutationTrackedList<TMagic> trackedSource &&
                   trackedSource.Version == _sourceVersion;
        }

        public static MagicMetadataCatalog Build(IList<TMagic> source)
        {
            int sourceVersion = source is MutationTrackedList<TMagic> trackedSource
                ? trackedSource.Version
                : 0;
            if (source == null || source.Count == 0)
            {
                return new MagicMetadataCatalog(
                    source,
                    sourceVersion,
                    EmptyById,
                    EmptyByName,
                    EmptyByName);
            }

            var byId = new Dictionary<ushort, TMagic>(source.Count);
            var byName = new Dictionary<string, TMagic>(source.Count, StringComparer.OrdinalIgnoreCase);
            var byNormalizedName = new Dictionary<string, TMagic>(source.Count, StringComparer.OrdinalIgnoreCase);
            var ambiguousNormalizedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (var index = 0; index < source.Count; index++)
            {
                TMagic magic = source[index];
                if (magic == null)
                {
                    continue;
                }

                byId.TryAdd(magic.wMagicID, magic);
                if (string.IsNullOrWhiteSpace(magic.sMagicName))
                {
                    continue;
                }

                byName.TryAdd(magic.sMagicName, magic);
                string normalizedName = ItemNameNormalizer.NormalizeForLookup(magic.sMagicName);
                if (string.IsNullOrWhiteSpace(normalizedName) || ambiguousNormalizedNames.Contains(normalizedName))
                {
                    continue;
                }

                if (!byNormalizedName.TryAdd(normalizedName, magic))
                {
                    byNormalizedName.Remove(normalizedName);
                    ambiguousNormalizedNames.Add(normalizedName);
                }
            }

            return new MagicMetadataCatalog(
                source,
                sourceVersion,
                byId.ToFrozenDictionary(),
                byName.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase),
                byNormalizedName.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase));
        }

        public bool TryGetById(int magicId, out TMagic magic)
        {
            if ((uint)magicId > ushort.MaxValue)
            {
                magic = null;
                return false;
            }

            return _byId.TryGetValue((ushort)magicId, out magic);
        }

        public bool TryGetByName(string magicName, out TMagic magic)
        {
            if (string.IsNullOrWhiteSpace(magicName))
            {
                magic = null;
                return false;
            }

            return _byName.TryGetValue(magicName, out magic);
        }

        public bool TryGetByNormalizedName(string magicOrBookName, out TMagic magic)
        {
            string normalizedName = ItemNameNormalizer.NormalizeForLookup(magicOrBookName);
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                magic = null;
                return false;
            }

            return _byNormalizedName.TryGetValue(normalizedName, out magic);
        }
    }
}
