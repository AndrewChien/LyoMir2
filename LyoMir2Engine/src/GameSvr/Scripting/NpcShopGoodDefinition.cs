namespace GameSvr.Scripting
{
    public readonly struct NpcShopGoodDefinition
    {
        public string ItemName { get; }
        public ushort Count { get; }
        public int RefillTimeMinutes { get; }

        public NpcShopGoodDefinition(string itemName, ushort count = 1, int refillTimeMinutes = 0)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                throw new ArgumentException("ItemName 不能为空。", nameof(itemName));
            }

            ItemName = itemName.Trim();
            Count = count <= 0 ? (ushort)1 : count;
            RefillTimeMinutes = Math.Max(0, refillTimeMinutes);
        }

        public override string ToString() => $"{ItemName} x{Count}/{RefillTimeMinutes}m";
    }
}
