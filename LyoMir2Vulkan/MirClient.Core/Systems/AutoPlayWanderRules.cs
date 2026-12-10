namespace MirClient.Core.Systems;

public static class AutoPlayWanderRules
{
    public const int MaxAttempts = 16;

    public static AutoPlayWanderDecision TrySelectTarget(
        int selfX,
        int selfY,
        int mapWidth,
        int mapHeight,
        byte currentDirection,
        Func<int, int, bool> canWalk,
        Func<int> random28,
        Func<int> random8)
    {
        ArgumentNullException.ThrowIfNull(canWalk);
        ArgumentNullException.ThrowIfNull(random28);
        ArgumentNullException.ThrowIfNull(random8);

        if (mapWidth <= 0 || mapHeight <= 0)
            return AutoPlayWanderDecision.NotFound;

        byte direction = NormalizeDirection(currentDirection);
        if (random28() == 0)
            direction = NormalizeDirection(random8());

        List<byte>? turnDirections = null;
        for (int attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (TryStepInMap(selfX, selfY, mapWidth, mapHeight, direction, steps: 2, out int twoX, out int twoY))
            {
                if (canWalk(twoX, twoY))
                    return AutoPlayWanderDecision.Move(twoX, twoY, direction, AutoPlayWanderAction.Run, attempt + 1, turnDirections);

                direction = NormalizeDirection(random8());
                continue;
            }

            (int oneX, int oneY) = Step(selfX, selfY, direction, steps: 1);
            if (IsInsideMap(oneX, oneY, mapWidth, mapHeight) && canWalk(oneX, oneY))
                return AutoPlayWanderDecision.Move(oneX, oneY, direction, AutoPlayWanderAction.Walk, attempt + 1, turnDirections);

            (turnDirections ??= new List<byte>(MaxAttempts)).Add(NormalizeDirection(random8()));
        }

        return AutoPlayWanderDecision.NotFoundWithTurns(turnDirections);
    }

    private static byte NormalizeDirection(int direction) => (byte)(((direction % 8) + 8) % 8);

    private static bool TryStepInMap(
        int x,
        int y,
        int mapWidth,
        int mapHeight,
        byte direction,
        int steps,
        out int targetX,
        out int targetY)
    {
        (targetX, targetY) = Step(x, y, direction, steps);
        return IsInsideMap(targetX, targetY, mapWidth, mapHeight) &&
               (targetX != x || targetY != y);
    }

    private static bool IsInsideMap(int x, int y, int mapWidth, int mapHeight) =>
        (uint)x < (uint)mapWidth && (uint)y < (uint)mapHeight;

    private static (int X, int Y) Step(int x, int y, byte direction, int steps)
    {
        for (int i = 0; i < steps; i++)
            (x, y) = AutoPlayPathMoveRules.StepByLegacyDirection(x, y, direction);

        return (x, y);
    }
}

public readonly record struct AutoPlayWanderDecision(
    bool Found,
    int TargetX,
    int TargetY,
    byte Direction,
    AutoPlayWanderAction Action,
    int Attempts,
    IReadOnlyList<byte> TurnDirections)
{
    public static AutoPlayWanderDecision NotFound => new(
        Found: false,
        TargetX: 0,
        TargetY: 0,
        Direction: 0,
        AutoPlayWanderAction.None,
        Attempts: AutoPlayWanderRules.MaxAttempts,
        TurnDirections: Array.Empty<byte>());

    public static AutoPlayWanderDecision NotFoundWithTurns(IReadOnlyCollection<byte>? turnDirections) => new(
        Found: false,
        TargetX: 0,
        TargetY: 0,
        Direction: 0,
        AutoPlayWanderAction.None,
        Attempts: AutoPlayWanderRules.MaxAttempts,
        TurnDirections: ToTurnDirectionArray(turnDirections));

    public static AutoPlayWanderDecision Move(
        int targetX,
        int targetY,
        byte direction,
        AutoPlayWanderAction action,
        int attempts,
        IReadOnlyCollection<byte>? turnDirections = null) => new(
            Found: true,
            targetX,
            targetY,
            direction,
            action,
            attempts,
            ToTurnDirectionArray(turnDirections));

    private static byte[] ToTurnDirectionArray(IReadOnlyCollection<byte>? turnDirections)
    {
        if (turnDirections is not { Count: > 0 })
            return Array.Empty<byte>();

        byte[] result = new byte[turnDirections.Count];
        int index = 0;
        foreach (byte direction in turnDirections)
            result[index++] = direction;

        return result;
    }
}

public enum AutoPlayWanderAction
{
    None = 0,
    Walk = 1,
    Run = 2
}
