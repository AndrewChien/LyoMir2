namespace GameSvr.Scripting
{
    internal sealed class CSharpDropGroupRuntimeItem : CSharpDropRuntimeItem
    {
        public CSharpDropGroupRuntimeItem(
            string dropTableKey,
            DropEntryDefinition entry,
            IReadOnlyList<Func<DropAttemptContext, bool>> conditions,
            IReadOnlyList<CSharpDropRuntimeItem> children,
            bool random,
            bool first)
            : base(dropTableKey, entry, conditions)
        {
            Children = children?.Where(child => child != null).ToArray()
                ?? Array.Empty<CSharpDropRuntimeItem>();
            Random = random;
            First = first;
            ItemName = "[group]";
            Count = 1;
        }

        public IReadOnlyList<CSharpDropRuntimeItem> Children { get; }
        public bool Random { get; }
        public bool First { get; }
    }
}
