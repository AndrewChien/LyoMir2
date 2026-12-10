using System.Collections;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using SystemModule;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class RobotSnapshotCloneBenchmarks
{
    private string[] _useItemNames = null!;
    private TUserItem?[] _useItems = null!;
    private List<TUserItem?> _items = null!;
    private List<SnapshotMagic?> _magics = null!;
    private List<string> _bagItemNames = null!;
    private ArrayList _sayMessages = null!;
    private List<ushort> _generatedMagicIds = null!;
    private List<int> _generatedBagItemMakeIndexes = null!;

    [GlobalSetup]
    public void Setup()
    {
        _useItemNames = Enumerable.Range(0, 13).Select(index => $"UseItem-{index}").ToArray();
        _useItems = new TUserItem?[13];
        for (var index = 0; index < _useItems.Length; index += 2)
        {
            _useItems[index] = CreateItem(index);
        }

        _items = new List<TUserItem?>(49);
        for (var index = 0; index < 48; index++)
        {
            _items.Add(CreateItem(100 + index));
        }
        _items.Add(null);

        _magics = new List<SnapshotMagic?>(17);
        for (var index = 0; index < 16; index++)
        {
            _magics.Add(new SnapshotMagic
            {
                MagicId = (ushort)(60 + index),
                Level = (byte)(index % 4),
                TrainingPoint = index * 100
            });
        }
        _magics.Add(null);

        _bagItemNames = Enumerable.Range(0, 48).Select(index => $"BagItem-{index}").ToList();
        _sayMessages = new ArrayList(13);
        for (var index = 0; index < 12; index++)
        {
            _sayMessages.Add($"Message-{index}");
        }
        _sayMessages.Add(null);

        _generatedMagicIds = Enumerable.Range(60, 16).Select(index => (ushort)index).ToList();
        _generatedBagItemMakeIndexes = Enumerable.Range(10_000, 48).ToList();
    }

    [Benchmark(Baseline = true)]
    public object LegacyLinqSnapshotClone()
    {
        return new SnapshotState
        {
            UseItemNames = _useItemNames.ToArray(),
            UseItems = CloneUseItems(_useItems, CloneUserItemLegacy),
            Items = _items.Select(CloneUserItemLegacy).ToList(),
            Magics = _magics.Select(CloneMagic).ToList(),
            BagItemNames = new List<string>(_bagItemNames),
            SayMessages = _sayMessages.Cast<object?>().ToList(),
            GeneratedMagicIds = _generatedMagicIds.ToList(),
            GeneratedBagItemMakeIndexes = _generatedBagItemMakeIndexes.ToList()
        };
    }

    [Benchmark]
    public object DirectLoopSnapshotClone()
    {
        return new SnapshotState
        {
            UseItemNames = CloneStringArray(_useItemNames),
            UseItems = CloneUseItems(_useItems, CloneUserItemDirect),
            Items = CloneItems(_items),
            Magics = CloneMagics(_magics),
            BagItemNames = CloneList(_bagItemNames),
            SayMessages = CloneObjects(_sayMessages),
            GeneratedMagicIds = CloneList(_generatedMagicIds),
            GeneratedBagItemMakeIndexes = CloneList(_generatedBagItemMakeIndexes)
        };
    }

    private static TUserItem CreateItem(int index)
    {
        var item = new TUserItem
        {
            MakeIndex = 10_000 + index,
            wIndex = (ushort)(500 + index),
            Dura = (ushort)(1_000 + index),
            DuraMax = (ushort)(2_000 + index)
        };
        item.btValue[0] = (byte)index;
        item.ItemAddBytes[0] = (byte)(index + 1);
        item.ItemAddInts[0] = index * 10;
        item.ItemAddTexts[0] = $"Add-{index}";
        return item;
    }

    private static string[] CloneStringArray(string[] source)
    {
        var result = new string[source.Length];
        Array.Copy(source, result, source.Length);
        return result;
    }

    private static TUserItem?[] CloneUseItems(
        TUserItem?[] source,
        Func<TUserItem?, TUserItem?> clone)
    {
        var result = new TUserItem?[source.Length];
        for (var index = 0; index < source.Length; index++)
        {
            result[index] = clone(source[index]);
        }
        return result;
    }

    private static List<TUserItem?> CloneItems(IList<TUserItem?> source)
    {
        var result = new List<TUserItem?>(source.Count);
        for (var index = 0; index < source.Count; index++)
        {
            result.Add(CloneUserItemDirect(source[index]));
        }
        return result;
    }

    private static List<SnapshotMagic?> CloneMagics(IList<SnapshotMagic?> source)
    {
        var result = new List<SnapshotMagic?>(source.Count);
        for (var index = 0; index < source.Count; index++)
        {
            result.Add(CloneMagic(source[index]));
        }
        return result;
    }

    private static List<object?> CloneObjects(ArrayList source)
    {
        var result = new List<object?>(source.Count);
        for (var index = 0; index < source.Count; index++)
        {
            result.Add(source[index]);
        }
        return result;
    }

    private static List<T> CloneList<T>(IList<T> source)
    {
        var result = new List<T>(source.Count);
        for (var index = 0; index < source.Count; index++)
        {
            result.Add(source[index]);
        }
        return result;
    }

    private static TUserItem? CloneUserItemLegacy(TUserItem? item)
    {
        return item == null
            ? null
            : new TUserItem(item) { btValue = item.btValue?.ToArray() ?? new byte[14] };
    }

    private static TUserItem? CloneUserItemDirect(TUserItem? item)
    {
        return item == null ? null : new TUserItem(item);
    }

    private static SnapshotMagic? CloneMagic(SnapshotMagic? magic)
    {
        return magic == null
            ? null
            : new SnapshotMagic
            {
                MagicId = magic.MagicId,
                Level = magic.Level,
                TrainingPoint = magic.TrainingPoint
            };
    }

    private sealed class SnapshotState
    {
        public string[] UseItemNames = null!;
        public TUserItem?[] UseItems = null!;
        public List<TUserItem?> Items = null!;
        public List<SnapshotMagic?> Magics = null!;
        public List<string> BagItemNames = null!;
        public List<object?> SayMessages = null!;
        public List<ushort> GeneratedMagicIds = null!;
        public List<int> GeneratedBagItemMakeIndexes = null!;
    }

    private sealed class SnapshotMagic
    {
        public ushort MagicId;
        public byte Level;
        public int TrainingPoint;
    }
}
