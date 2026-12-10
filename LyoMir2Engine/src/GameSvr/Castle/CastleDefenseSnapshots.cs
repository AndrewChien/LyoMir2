namespace GameSvr
{
    public enum CastleDoorRuntimeState
    {
        Unavailable = 0,
        Destroyed = 1,
        Opened = 2,
        Closed = 3
    }

    public enum CastleDefenseHireStatus
    {
        Available = 0,
        InvalidIndex = 1,
        AlreadyHired = 2,
        UnderWar = 3
    }

    public sealed record CastleDefenseUnitLayout(
        short X,
        short Y,
        string Name,
        ushort InitialHp,
        bool InitiallyOpen = false)
    {
        public static CastleDefenseUnitLayout Empty { get; } = new(0, 0, string.Empty, 0);
    }

    public sealed class CastleDefenseLayoutSnapshot
    {
        public static CastleDefenseLayoutSnapshot Empty { get; } = new(
            CastleDefenseUnitLayout.Empty,
            CastleDefenseUnitLayout.Empty,
            CastleDefenseUnitLayout.Empty,
            CastleDefenseUnitLayout.Empty,
            Enumerable.Repeat(CastleDefenseUnitLayout.Empty, Castle.MAXCASTLEARCHER).ToArray(),
            Enumerable.Repeat(CastleDefenseUnitLayout.Empty, Castle.MAXCALSTEGUARD).ToArray());

        public CastleDefenseLayoutSnapshot(
            CastleDefenseUnitLayout mainDoor,
            CastleDefenseUnitLayout leftWall,
            CastleDefenseUnitLayout centerWall,
            CastleDefenseUnitLayout rightWall,
            IReadOnlyList<CastleDefenseUnitLayout> archers,
            IReadOnlyList<CastleDefenseUnitLayout> guards)
        {
            MainDoor = mainDoor ?? CastleDefenseUnitLayout.Empty;
            LeftWall = leftWall ?? CastleDefenseUnitLayout.Empty;
            CenterWall = centerWall ?? CastleDefenseUnitLayout.Empty;
            RightWall = rightWall ?? CastleDefenseUnitLayout.Empty;
            Archers = Array.AsReadOnly((archers ?? Array.Empty<CastleDefenseUnitLayout>()).ToArray());
            Guards = Array.AsReadOnly((guards ?? Array.Empty<CastleDefenseUnitLayout>()).ToArray());
        }

        public CastleDefenseUnitLayout MainDoor { get; }
        public CastleDefenseUnitLayout LeftWall { get; }
        public CastleDefenseUnitLayout CenterWall { get; }
        public CastleDefenseUnitLayout RightWall { get; }
        public IReadOnlyList<CastleDefenseUnitLayout> Archers { get; }
        public IReadOnlyList<CastleDefenseUnitLayout> Guards { get; }
    }

    public sealed record CastleDefenseUnitRuntimeSnapshot(
        bool Exists,
        bool IsGhost,
        bool IsDead,
        bool IsOpened,
        int CurrentHp,
        int MaxHp,
        int CurrentX,
        int CurrentY)
    {
        public static CastleDefenseUnitRuntimeSnapshot Empty { get; } = new(
            false,
            false,
            false,
            false,
            0,
            0,
            0,
            0);
    }

    public sealed class CastleDefenseRuntimeSnapshot
    {
        public static CastleDefenseRuntimeSnapshot Empty { get; } = new(
            CastleDefenseUnitRuntimeSnapshot.Empty,
            CastleDefenseUnitRuntimeSnapshot.Empty,
            CastleDefenseUnitRuntimeSnapshot.Empty,
            CastleDefenseUnitRuntimeSnapshot.Empty,
            Enumerable.Repeat(CastleDefenseUnitRuntimeSnapshot.Empty, Castle.MAXCASTLEARCHER).ToArray(),
            Enumerable.Repeat(CastleDefenseUnitRuntimeSnapshot.Empty, Castle.MAXCALSTEGUARD).ToArray());

        public CastleDefenseRuntimeSnapshot(
            CastleDefenseUnitRuntimeSnapshot mainDoor,
            CastleDefenseUnitRuntimeSnapshot leftWall,
            CastleDefenseUnitRuntimeSnapshot centerWall,
            CastleDefenseUnitRuntimeSnapshot rightWall,
            IReadOnlyList<CastleDefenseUnitRuntimeSnapshot> archers,
            IReadOnlyList<CastleDefenseUnitRuntimeSnapshot> guards)
        {
            MainDoor = mainDoor ?? CastleDefenseUnitRuntimeSnapshot.Empty;
            LeftWall = leftWall ?? CastleDefenseUnitRuntimeSnapshot.Empty;
            CenterWall = centerWall ?? CastleDefenseUnitRuntimeSnapshot.Empty;
            RightWall = rightWall ?? CastleDefenseUnitRuntimeSnapshot.Empty;
            Archers = Array.AsReadOnly((archers ?? Array.Empty<CastleDefenseUnitRuntimeSnapshot>()).ToArray());
            Guards = Array.AsReadOnly((guards ?? Array.Empty<CastleDefenseUnitRuntimeSnapshot>()).ToArray());
        }

        public CastleDefenseUnitRuntimeSnapshot MainDoor { get; }
        public CastleDefenseUnitRuntimeSnapshot LeftWall { get; }
        public CastleDefenseUnitRuntimeSnapshot CenterWall { get; }
        public CastleDefenseUnitRuntimeSnapshot RightWall { get; }
        public IReadOnlyList<CastleDefenseUnitRuntimeSnapshot> Archers { get; }
        public IReadOnlyList<CastleDefenseUnitRuntimeSnapshot> Guards { get; }
    }
}
