namespace MirClient.Core.Systems;

public static class AutoPlayMiniMapRules
{
    public const int Size = 200;
    public const int OverRouteDistance = 22;
    public const int OverRouteMoveSteps = 14;
    public const string AutoPlayRunningMessage = "[挂机] 请先停止挂机,再设置挂机路线";
    public const string UnreachableMessage = "[挂机] 目标坐标点不可到达";
    public const string FirstPointTooFarMessage = "[挂机] 坐标起点距离过远,请重新设置!!!";
    public const string PointTooFarMessage = "[挂机] 目标坐标距离过远,请重新设置较近的坐标点!!!";
    public const string PointTooNearMessage = "[挂机] 目标坐标距离过近,请重新设置较远的坐标点!!!";

    public static bool ShouldDraw(bool openAutoPlay) => openAutoPlay;

    public static bool TryResolveCoordinate(
        float controlLeft,
        float controlTop,
        int mapWidth,
        int mapHeight,
        float mouseX,
        float mouseY,
        out int mapX,
        out int mapY)
    {
        mapX = 0;
        mapY = 0;

        if (mapWidth <= 0 || mapHeight <= 0)
            return false;

        float localX = mouseX - controlLeft;
        float localY = mouseY - controlTop;
        if (localX < 0 || localX > Size || localY < 0 || localY > Size)
            return false;

        mapX = (int)MathF.Round(localX * (mapWidth / (float)Size));
        mapY = (int)MathF.Round(localY * (mapHeight / (float)Size));
        return true;
    }

    public static bool TryBuildHoverText(
        float controlLeft,
        float controlTop,
        int mapWidth,
        int mapHeight,
        float mouseX,
        float mouseY,
        out int mapX,
        out int mapY,
        out string text,
        out float textRight,
        out float textY)
    {
        text = string.Empty;
        textRight = 0;
        textY = 0;

        if (!TryResolveCoordinate(controlLeft, controlTop, mapWidth, mapHeight, mouseX, mouseY, out mapX, out mapY))
            return false;

        text = $"(鼠标左键设路点,右键清除){mapX}:{mapY}";
        textRight = controlLeft + 198;
        textY = controlTop + 186;
        return true;
    }

    public static bool TryProjectMapPoint(
        int textureWidth,
        int textureHeight,
        int mapX,
        int mapY,
        out int pixelX,
        out int pixelY)
    {
        pixelX = 0;
        pixelY = 0;

        if (textureWidth <= 0 || textureHeight <= 0)
            return false;

        float rx = textureWidth / (Size * 1.5f);
        float ry = textureHeight / (float)Size;
        if (rx <= 0.0001f || ry <= 0.0001f)
            return false;

        pixelX = (int)MathF.Round(mapX / rx);
        pixelY = (int)MathF.Round(mapY / ry);
        return true;
    }

    public static AutoPlayMiniMapAddResult TryAddPathPoint(
        IReadOnlyList<AutoPlayMiniMapPoint>? existingPath,
        int selfX,
        int selfY,
        int targetX,
        int targetY,
        bool isWalkable,
        bool autoPlayRunning)
    {
        if (autoPlayRunning)
            return AutoPlayMiniMapAddResult.Reject(AutoPlayMiniMapAddStatus.AutoPlayRunning, AutoPlayRunningMessage);

        if (!isWalkable)
            return AutoPlayMiniMapAddResult.Reject(AutoPlayMiniMapAddStatus.Unreachable, UnreachableMessage);

        int count = existingPath?.Count ?? 0;
        if (count <= 0)
        {
            if (Math.Abs(targetX - selfX) >= 60 || Math.Abs(targetY - selfY) >= 50)
                return AutoPlayMiniMapAddResult.Reject(AutoPlayMiniMapAddStatus.FirstPointTooFar, FirstPointTooFarMessage);

            return AutoPlayMiniMapAddResult.Added(new AutoPlayMiniMapPoint(targetX, targetY));
        }

        AutoPlayMiniMapPoint last = existingPath![count - 1];
        int dx = Math.Abs(last.X - targetX);
        int dy = Math.Abs(last.Y - targetY);
        if (dx >= 24 || dy >= 24)
            return AutoPlayMiniMapAddResult.Reject(AutoPlayMiniMapAddStatus.PointTooFar, PointTooFarMessage);

        if (dx <= 5 && dy <= 5)
            return AutoPlayMiniMapAddResult.Reject(AutoPlayMiniMapAddStatus.PointTooNear, PointTooNearMessage);

        return AutoPlayMiniMapAddResult.Added(new AutoPlayMiniMapPoint(targetX, targetY));
    }
}

public sealed class AutoPlayMiniMapPathState
{
    private readonly List<AutoPlayMiniMapPoint> _path = new();
    private readonly List<AutoPlayMiniMapPoint> _secondaryPath = new();

    public IReadOnlyList<AutoPlayMiniMapPoint> Path => _path;
    public IReadOnlyList<AutoPlayMiniMapPoint> SecondaryPath => _secondaryPath;
    public bool AutoPlayEnabled { get; private set; }
    public bool AutoPlayRunning { get; private set; }
    public bool GoBack { get; private set; }
    public int Step { get; private set; } = -1;
    public int OverZoneStepsRemaining { get; private set; }
    public AutoPlayMiniMapPoint LastPoint { get; private set; } = new(-1, -1);

    public void SetAutoPlayRunning(bool running)
    {
        AutoPlayEnabled = running;
        AutoPlayRunning = running;
        if (!running)
            OverZoneStepsRemaining = 0;
    }

    public void StartFollowingPath()
    {
        AutoPlayEnabled = true;
        AutoPlayRunning = true;
        Step = _path.Count > 0 ? 0 : -1;
        GoBack = false;
        OverZoneStepsRemaining = 0;
        LastPoint = new AutoPlayMiniMapPoint(-1, -1);
    }

    public void StartRouteFromCurrentPosition(int selfX, int selfY)
    {
        AutoPlayEnabled = true;
        AutoPlayRunning = true;
        GoBack = false;
        OverZoneStepsRemaining = 0;
        LastPoint = new AutoPlayMiniMapPoint(-1, -1);
        Step = SelectNearestStep(_path, selfX, selfY);
    }

    public void ReanchorRoute(int selfX, int selfY)
    {
        if (_path.Count == 0)
        {
            Step = -1;
            GoBack = false;
            OverZoneStepsRemaining = 0;
            LastPoint = new AutoPlayMiniMapPoint(-1, -1);
            return;
        }

        Step = SelectNearestStep(_path, selfX, selfY);
        if (Step < 0)
            Step = 0;
        GoBack = false;
        OverZoneStepsRemaining = 0;
        LastPoint = new AutoPlayMiniMapPoint(-1, -1);
    }

    public int SelectNearestStep(int selfX, int selfY) => SelectNearestStep(_path, selfX, selfY);

    public void ReplacePath(IEnumerable<AutoPlayMiniMapPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        _path.Clear();
        _path.AddRange(points);

        if (_path.Count == 0)
        {
            StopRoute();
            return;
        }

        if (!AutoPlayRunning)
        {
            Step = -1;
            GoBack = false;
            OverZoneStepsRemaining = 0;
            LastPoint = new AutoPlayMiniMapPoint(-1, -1);
            return;
        }

        if (Step >= _path.Count)
            Step = _path.Count - 1;
    }

    public AutoPlayMiniMapPathSnapshot CaptureSnapshot() =>
        new(
            Path: _path.ToArray(),
            SecondaryPath: _secondaryPath.ToArray(),
            AutoPlayEnabled,
            AutoPlayRunning,
            GoBack,
            Step,
            OverZoneStepsRemaining,
            LastPoint);

    public void RestoreSnapshot(AutoPlayMiniMapPathSnapshot snapshot)
    {
        _path.Clear();
        if (snapshot.Path != null)
            _path.AddRange(snapshot.Path);

        _secondaryPath.Clear();
        if (snapshot.SecondaryPath != null)
            _secondaryPath.AddRange(snapshot.SecondaryPath);

        AutoPlayEnabled = snapshot.AutoPlayEnabled;
        AutoPlayRunning = snapshot.AutoPlayRunning;
        GoBack = snapshot.GoBack;
        OverZoneStepsRemaining = Math.Max(0, snapshot.OverZoneStepsRemaining);
        LastPoint = snapshot.LastPoint;

        if (_path.Count == 0)
        {
            StopRoute();
            return;
        }

        Step = snapshot.Step < 0 ? -1 : Math.Min(snapshot.Step, _path.Count - 1);
        if (!AutoPlayRunning)
            OverZoneStepsRemaining = 0;
    }

    public void StopRoute()
    {
        AutoPlayEnabled = false;
        AutoPlayRunning = false;
        GoBack = false;
        Step = -1;
        OverZoneStepsRemaining = 0;
        LastPoint = new AutoPlayMiniMapPoint(-1, -1);
    }

    public bool TryGetCurrentRoutePoint(out AutoPlayMiniMapPoint point)
    {
        if (Step < 0 || Step >= _path.Count)
        {
            point = default;
            return false;
        }

        point = _path[Step];
        return true;
    }

    public bool TryGetRoutePoint(out AutoPlayMiniMapPoint point) => TryGetCurrentRoutePoint(out point);

    public bool TryGetOverZoneReturnTarget(int selfX, int selfY, out AutoPlayMiniMapPoint target)
    {
        target = default;

        if (!AutoPlayRunning || Step < 0 || Step >= _path.Count)
            return false;

        if (OverZoneStepsRemaining > 0)
            return TryGetOverZoneCurrentTarget(out target);

        AutoPlayMiniMapPoint currentPoint = _path[Step];
        if (LastPoint.X >= 0)
        {
            if (IsOverRouteDistance(LastPoint, selfX, selfY) &&
                IsOverRouteDistance(currentPoint, selfX, selfY))
            {
                OverZoneStepsRemaining = AutoPlayMiniMapRules.OverRouteMoveSteps;
                target = LastPoint;
                return true;
            }
        }
        else if (IsOverRouteDistance(currentPoint, selfX, selfY))
        {
            OverZoneStepsRemaining = AutoPlayMiniMapRules.OverRouteMoveSteps;
            target = currentPoint;
            return true;
        }

        return false;
    }

    public void RegisterAutoMoveStepSent()
    {
        if (OverZoneStepsRemaining > 0)
            OverZoneStepsRemaining--;
    }

    public bool TryAdvanceRouteIfReached(int selfX, int selfY)
    {
        if (!AutoPlayRunning || Step < 0 || Step >= _path.Count)
            return false;

        AutoPlayMiniMapPoint currentPoint = _path[Step];
        if (Math.Abs(currentPoint.X - selfX) > 3 || Math.Abs(currentPoint.Y - selfY) > 3)
            return false;

        if (_path.Count == 1)
            return false;

        if (_path.Count == 2)
        {
            LastPoint = currentPoint;
            Step = Step == 0 ? 1 : 0;
            GoBack = false;
            return true;
        }

        if (Step >= _path.Count - 1)
        {
            AutoPlayMiniMapPoint firstPoint = _path[0];
            if (Math.Abs(currentPoint.X - firstPoint.X) >= 36 || Math.Abs(currentPoint.Y - firstPoint.Y) >= 36)
            {
                GoBack = true;
                LastPoint = currentPoint;
                Step = Math.Max(0, Step - 1);
            }
            else
            {
                GoBack = false;
                LastPoint = currentPoint;
                Step = 0;
            }

            return true;
        }

        if (GoBack)
        {
            LastPoint = currentPoint;
            Step = Step <= 0 ? 0 : Step - 1;
            if (Step == 0)
                GoBack = false;
            return true;
        }

        LastPoint = currentPoint;
        Step++;
        return true;
    }

    private bool TryGetOverZoneCurrentTarget(out AutoPlayMiniMapPoint target)
    {
        if (LastPoint.X >= 0)
        {
            target = LastPoint;
            return true;
        }

        return TryGetCurrentRoutePoint(out target);
    }

    private static bool IsOverRouteDistance(AutoPlayMiniMapPoint point, int selfX, int selfY)
    {
        return Math.Abs(point.X - selfX) >= AutoPlayMiniMapRules.OverRouteDistance ||
               Math.Abs(point.Y - selfY) >= AutoPlayMiniMapRules.OverRouteDistance;
    }

    public static int SelectNearestStep(IReadOnlyList<AutoPlayMiniMapPoint> path, int selfX, int selfY)
    {
        if (path.Count == 0)
            return -1;

        int bestIndex = 0;
        int bestDistance = int.MaxValue;
        for (int index = 0; index < path.Count; index++)
        {
            AutoPlayMiniMapPoint point = path[index];
            int distance = Math.Abs(point.X - selfX) + Math.Abs(point.Y - selfY);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = index;
            }
        }

        return bestIndex;
    }

    public AutoPlayMiniMapAddResult TryAddPathPoint(int selfX, int selfY, int targetX, int targetY, bool isWalkable)
    {
        AutoPlayMiniMapAddResult result = AutoPlayMiniMapRules.TryAddPathPoint(
            _path,
            selfX,
            selfY,
            targetX,
            targetY,
            isWalkable,
            AutoPlayRunning);

        if (result.Status == AutoPlayMiniMapAddStatus.Added && result.Point is { } point)
            _path.Add(point);

        return result;
    }

    public void ReplaceSecondaryPath(IEnumerable<AutoPlayMiniMapPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        _secondaryPath.Clear();
        _secondaryPath.AddRange(points);
    }

    public void ClearByRightClick()
        => ClearByMapChange();

    public void ClearByMapChange()
    {
        StopRoute();
        _path.Clear();
        _secondaryPath.Clear();
    }
}

public readonly record struct AutoPlayMiniMapPoint(int X, int Y);

public sealed record AutoPlayMiniMapPathSnapshot(
    IReadOnlyList<AutoPlayMiniMapPoint>? Path,
    IReadOnlyList<AutoPlayMiniMapPoint>? SecondaryPath,
    bool AutoPlayEnabled,
    bool AutoPlayRunning,
    bool GoBack,
    int Step,
    int OverZoneStepsRemaining,
    AutoPlayMiniMapPoint LastPoint);

public readonly record struct AutoPlayMiniMapAddResult(
    AutoPlayMiniMapAddStatus Status,
    AutoPlayMiniMapPoint? Point,
    string Message)
{
    public static AutoPlayMiniMapAddResult Added(AutoPlayMiniMapPoint point) =>
        new(AutoPlayMiniMapAddStatus.Added, point, string.Empty);

    public static AutoPlayMiniMapAddResult Reject(AutoPlayMiniMapAddStatus status, string message) =>
        new(status, null, message);
}

public enum AutoPlayMiniMapAddStatus
{
    Added,
    AutoPlayRunning,
    Unreachable,
    FirstPointTooFar,
    PointTooFar,
    PointTooNear
}
