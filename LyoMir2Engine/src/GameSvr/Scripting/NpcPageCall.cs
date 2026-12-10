namespace GameSvr.Scripting
{
    public sealed class NpcPageCall
    {
        public NpcPageCall(
            string npcFileName,
            int npcObjectId,
            string pageKey,
            string definitionKey,
            IReadOnlyList<string> args,
            string input)
        {
            NpcFileName = npcFileName ?? string.Empty;
            NpcObjectId = npcObjectId;
            PageKey = pageKey ?? string.Empty;
            DefinitionKey = definitionKey ?? string.Empty;
            Args = args ?? Array.Empty<string>();
            Input = input ?? string.Empty;
        }

        public string NpcFileName { get; }
        public int NpcObjectId { get; }
        public string PageKey { get; }
        public string DefinitionKey { get; }
        public IReadOnlyList<string> Args { get; }
        public string Input { get; }
    }
}
