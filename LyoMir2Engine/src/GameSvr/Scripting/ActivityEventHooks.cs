using SystemModule;

namespace GameSvr.Scripting
{
    public enum ActivitySourceType : byte
    {
        Unknown = 0,
        Conquest = 1,
        Dragon = 2
    }

    public enum ActivityProgressKind : byte
    {
        State = 1,
        Wave = 2
    }

    public enum ActivityProgressReason : byte
    {
        Unknown = 0,
        Start = 1,
        Advance = 2,
        Regress = 3,
        End = 4
    }

    public enum ActivityResultReason : byte
    {
        Unknown = 0,
        Capture = 1,
        Complete = 2
    }

    public enum ActivityRewardReason : byte
    {
        Unknown = 0,
        WaveAdvance = 1,
        Complete = 2
    }

    public readonly struct ActivityRewardDropArea
    {
        public ActivityRewardDropArea(int left, int top, int right, int bottom)
        {
            if (left > right)
            {
                throw new ArgumentException("left 不能大于 right。", nameof(left));
            }

            if (top > bottom)
            {
                throw new ArgumentException("top 不能大于 bottom。", nameof(top));
            }

            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public int Left { get; }
        public int Top { get; }
        public int Right { get; }
        public int Bottom { get; }
    }

    public sealed class ActivityDescriptor
    {
        public ActivityDescriptor(
            ActivitySourceType sourceType,
            string activityKey,
            string displayName,
            string mapFileName,
            string mapName = "",
            int sourceIndex = 0,
            object source = null)
        {
            if (string.IsNullOrWhiteSpace(activityKey))
            {
                throw new ArgumentException("activityKey 不能为空。", nameof(activityKey));
            }

            SourceType = sourceType;
            ActivityKey = LogicKey.NormalizeOrThrow(activityKey);
            DisplayName = displayName ?? string.Empty;
            MapFileName = mapFileName ?? string.Empty;
            MapName = mapName ?? string.Empty;
            SourceIndex = sourceIndex;
            Source = source;
        }

        public ActivitySourceType SourceType { get; }
        public string ActivityKey { get; }
        public string DisplayName { get; }
        public string MapFileName { get; }
        public string MapName { get; }
        public int SourceIndex { get; }
        public object Source { get; }
    }

    public sealed class ActivityProgressRequest
    {
        public ActivityProgressRequest(
            ActivityDescriptor descriptor,
            ActivityProgressKind kind,
            ActivityProgressReason reason,
            int previousValue,
            int value,
            int maxValue,
            TUserCastle castle = null,
            object source = null)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Kind = kind;
            Reason = reason;
            PreviousValue = previousValue;
            Value = value;
            MaxValue = maxValue;
            Castle = castle;
            Source = source;
        }

        public ActivityDescriptor Descriptor { get; }
        public ActivityProgressKind Kind { get; }
        public ActivityProgressReason Reason { get; }
        public int PreviousValue { get; }
        public int Value { get; set; }
        public int MaxValue { get; }
        public TUserCastle Castle { get; }
        public object Source { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class ActivityProgressResult
    {
        public ActivityProgressResult(
            ActivityDescriptor descriptor,
            ActivityProgressKind kind,
            ActivityProgressReason reason,
            int previousValue,
            int value,
            int maxValue,
            bool executedLegacy,
            ScriptHookResult decision,
            TUserCastle castle = null,
            object source = null)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Kind = kind;
            Reason = reason;
            PreviousValue = previousValue;
            Value = value;
            MaxValue = maxValue;
            ExecutedLegacy = executedLegacy;
            Decision = decision;
            Castle = castle;
            Source = source;
        }

        public ActivityDescriptor Descriptor { get; }
        public ActivityProgressKind Kind { get; }
        public ActivityProgressReason Reason { get; }
        public int PreviousValue { get; }
        public int Value { get; }
        public int MaxValue { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
        public TUserCastle Castle { get; }
        public object Source { get; }
    }

    public sealed class ActivityResultRequest
    {
        public ActivityResultRequest(
            ActivityDescriptor descriptor,
            ActivityResultReason reason,
            Association previousWinner,
            Association winner,
            TPlayObject actor,
            bool endWar,
            TUserCastle castle = null,
            object source = null)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Reason = reason;
            PreviousWinner = previousWinner;
            Winner = winner;
            Actor = actor;
            EndWar = endWar;
            Castle = castle;
            Source = source;
        }

        public ActivityDescriptor Descriptor { get; }
        public ActivityResultReason Reason { get; }
        public Association PreviousWinner { get; }
        public Association Winner { get; set; }
        public TPlayObject Actor { get; }
        public bool EndWar { get; set; }
        public TUserCastle Castle { get; }
        public object Source { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class ActivityResult
    {
        public ActivityResult(
            ActivityDescriptor descriptor,
            ActivityResultReason reason,
            Association previousWinner,
            Association winner,
            TPlayObject actor,
            bool endedWar,
            bool executedLegacy,
            ScriptHookResult decision,
            TUserCastle castle = null,
            object source = null)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Reason = reason;
            PreviousWinner = previousWinner;
            Winner = winner;
            Actor = actor;
            EndedWar = endedWar;
            ExecutedLegacy = executedLegacy;
            Decision = decision;
            Castle = castle;
            Source = source;
        }

        public ActivityDescriptor Descriptor { get; }
        public ActivityResultReason Reason { get; }
        public Association PreviousWinner { get; }
        public Association Winner { get; }
        public TPlayObject Actor { get; }
        public bool EndedWar { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
        public TUserCastle Castle { get; }
        public object Source { get; }
    }

    public sealed class ActivityRewardRequest
    {
        public ActivityRewardRequest(
            ActivityDescriptor descriptor,
            ActivityRewardReason reason,
            int rewardLevel,
            uint gold,
            IReadOnlyList<TUserItem> items,
            TBaseObject owner,
            long ownerDuration,
            ActivityRewardDropArea dropArea,
            object source = null)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Reason = reason;
            RewardLevel = rewardLevel;
            Gold = gold;
            Items = CloneItems(items);
            Owner = owner;
            OwnerDuration = ownerDuration;
            DropArea = dropArea;
            Source = source;
        }

        public ActivityDescriptor Descriptor { get; }
        public ActivityRewardReason Reason { get; }
        public int RewardLevel { get; set; }
        public uint Gold { get; set; }
        public List<TUserItem> Items { get; set; }
        public TBaseObject Owner { get; set; }
        public long OwnerDuration { get; set; }
        public ActivityRewardDropArea DropArea { get; set; }
        public object Source { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;

        internal static List<TUserItem> CloneItems(IReadOnlyList<TUserItem> source)
        {
            if (source == null || source.Count == 0)
            {
                return new List<TUserItem>(0);
            }

            var items = new List<TUserItem>(source.Count);
            foreach (var item in source)
            {
                if (item == null)
                {
                    continue;
                }

                items.Add(CloneItem(item));
            }

            return items;
        }

        private static TUserItem CloneItem(TUserItem source)
        {
            return new TUserItem(source)
            {
                btValue = source.btValue == null ? null : (byte[])source.btValue.Clone()
            };
        }
    }

    public sealed class ActivityRewardResult
    {
        public ActivityRewardResult(
            ActivityDescriptor descriptor,
            ActivityRewardReason reason,
            int rewardLevel,
            uint requestedGold,
            uint distributedGold,
            IReadOnlyList<TUserItem> items,
            int distributedItemCount,
            TBaseObject owner,
            long ownerDuration,
            ActivityRewardDropArea dropArea,
            bool success,
            bool executedLegacy,
            ScriptHookResult decision,
            object source = null)
        {
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            Reason = reason;
            RewardLevel = rewardLevel;
            RequestedGold = requestedGold;
            DistributedGold = distributedGold;
            Items = ActivityRewardRequest.CloneItems(items);
            DistributedItemCount = distributedItemCount;
            Owner = owner;
            OwnerDuration = ownerDuration;
            DropArea = dropArea;
            Success = success;
            ExecutedLegacy = executedLegacy;
            Decision = decision;
            Source = source;
        }

        public ActivityDescriptor Descriptor { get; }
        public ActivityRewardReason Reason { get; }
        public int RewardLevel { get; }
        public uint RequestedGold { get; }
        public uint DistributedGold { get; }
        public List<TUserItem> Items { get; }
        public int DistributedItemCount { get; }
        public TBaseObject Owner { get; }
        public long OwnerDuration { get; }
        public ActivityRewardDropArea DropArea { get; }
        public bool Success { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
        public object Source { get; }
    }
}
