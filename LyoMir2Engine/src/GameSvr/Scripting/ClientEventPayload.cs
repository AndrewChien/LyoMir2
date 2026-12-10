namespace GameSvr.Scripting
{
    public enum ClientEventKind
    {
        Unknown = 0,
        SpecialNpcClick = 1
    }

    public sealed class ClientEventPayload
    {
        public ClientEventPayload(ClientEventKind kind, int npcId)
        {
            Kind = kind;
            NpcId = npcId;
        }

        public ClientEventKind Kind { get; }

        public int NpcId { get; }
    }
}
