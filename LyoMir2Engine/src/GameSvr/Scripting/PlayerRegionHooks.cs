namespace GameSvr.Scripting
{
    public enum PlayerRegionEventType : byte
    {
        Enter = 1,
        Leave = 2
    }

    public enum PlayerRegionTransitionReason : byte
    {
        Unknown = 0,
        StartGame = 1,
        Walk = 2,
        Run = 3,
        Teleport = 4,
        MapMovement = 5,
        TownRevive = 6,
        Pushed = 7
    }

    public enum PlayerRegionShapeType : byte
    {
        Rectangle = 1,
        Polygon = 2
    }

    public readonly struct PlayerRegionPoint
    {
        public PlayerRegionPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public override string ToString() => X + "," + Y;
    }

    public readonly struct PlayerRegionBounds
    {
        public PlayerRegionBounds(int left, int top, int right, int bottom)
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

        public bool Contains(PlayerRegionPoint point)
        {
            return point.X >= Left
                && point.X <= Right
                && point.Y >= Top
                && point.Y <= Bottom;
        }
    }

    public interface IPlayerRegionShape
    {
        PlayerRegionShapeType ShapeType { get; }
        PlayerRegionBounds Bounds { get; }
        bool Contains(PlayerRegionPoint point);
    }

    internal sealed class PlayerRegionRectShape : IPlayerRegionShape
    {
        private readonly PlayerRegionBounds _bounds;

        public PlayerRegionRectShape(int left, int top, int right, int bottom)
        {
            _bounds = new PlayerRegionBounds(left, top, right, bottom);
        }

        public PlayerRegionShapeType ShapeType => PlayerRegionShapeType.Rectangle;
        public PlayerRegionBounds Bounds => _bounds;
        public bool Contains(PlayerRegionPoint point) => _bounds.Contains(point);
    }

    internal sealed class PlayerRegionPolygonShape : IPlayerRegionShape
    {
        private readonly PlayerRegionPoint[] _points;
        private readonly PlayerRegionBounds _bounds;

        public PlayerRegionPolygonShape(IReadOnlyList<PlayerRegionPoint> points)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            if (points.Count < 3)
            {
                throw new ArgumentException("多边形至少需要 3 个点。", nameof(points));
            }

            _points = new PlayerRegionPoint[points.Count];
            for (var i = 0; i < points.Count; i++)
            {
                _points[i] = points[i];
            }

            var minX = _points[0].X;
            var maxX = _points[0].X;
            var minY = _points[0].Y;
            var maxY = _points[0].Y;
            for (var i = 1; i < _points.Length; i++)
            {
                var point = _points[i];
                if (point.X < minX)
                {
                    minX = point.X;
                }

                if (point.X > maxX)
                {
                    maxX = point.X;
                }

                if (point.Y < minY)
                {
                    minY = point.Y;
                }

                if (point.Y > maxY)
                {
                    maxY = point.Y;
                }
            }

            _bounds = new PlayerRegionBounds(minX, minY, maxX, maxY);
        }

        public PlayerRegionShapeType ShapeType => PlayerRegionShapeType.Polygon;
        public PlayerRegionBounds Bounds => _bounds;

        public bool Contains(PlayerRegionPoint point)
        {
            if (!_bounds.Contains(point))
            {
                return false;
            }

            for (var i = 0; i < _points.Length; i++)
            {
                if (IsPointOnSegment(point, _points[i], _points[(i + 1) % _points.Length]))
                {
                    return true;
                }
            }

            var inside = false;
            for (var i = 0; i < _points.Length; i++)
            {
                var j = (i + _points.Length - 1) % _points.Length;
                var pi = _points[i];
                var pj = _points[j];
                var intersect = ((pi.Y > point.Y) != (pj.Y > point.Y))
                    && point.X < (double)(pj.X - pi.X) * (point.Y - pi.Y) / (pj.Y - pi.Y) + pi.X;
                if (intersect)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private static bool IsPointOnSegment(PlayerRegionPoint point, PlayerRegionPoint a, PlayerRegionPoint b)
        {
            var cross = (long)(point.Y - a.Y) * (b.X - a.X)
                - (long)(point.X - a.X) * (b.Y - a.Y);
            if (cross != 0)
            {
                return false;
            }

            var minX = Math.Min(a.X, b.X);
            var maxX = Math.Max(a.X, b.X);
            var minY = Math.Min(a.Y, b.Y);
            var maxY = Math.Max(a.Y, b.Y);
            return point.X >= minX
                && point.X <= maxX
                && point.Y >= minY
                && point.Y <= maxY;
        }
    }

    public sealed class PlayerRegionDefinition
    {
        public PlayerRegionDefinition(string mapFileName, string regionKey, IPlayerRegionShape shape)
        {
            if (string.IsNullOrWhiteSpace(mapFileName))
            {
                throw new ArgumentException("mapFileName 不能为空。", nameof(mapFileName));
            }

            if (string.IsNullOrWhiteSpace(regionKey))
            {
                throw new ArgumentException("regionKey 不能为空。", nameof(regionKey));
            }

            MapFileName = LogicKey.NormalizeOrThrow(mapFileName);
            RegionKey = LogicKey.NormalizeOrThrow(regionKey);
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
            Id = MapFileName + "/" + RegionKey;
        }

        public string Id { get; }
        public string MapFileName { get; }
        public string RegionKey { get; }
        public IPlayerRegionShape Shape { get; }
        public PlayerRegionShapeType ShapeType => Shape.ShapeType;
        public PlayerRegionBounds Bounds => Shape.Bounds;
        public bool Contains(int x, int y) => Shape.Contains(new PlayerRegionPoint(x, y));
        public bool Contains(PlayerRegionPoint point) => Shape.Contains(point);
    }

    public sealed class PlayerRegionRegistry
    {
        private readonly Dictionary<string, PlayerRegionDefinition> _definitions =
            new Dictionary<string, PlayerRegionDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<PlayerRegionDefinition>> _byMap =
            new Dictionary<string, List<PlayerRegionDefinition>>(StringComparer.Ordinal);

        public int Count => _definitions.Count;
        public IReadOnlyDictionary<string, PlayerRegionDefinition> Definitions => _definitions;

        public void Register(PlayerRegionDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (_definitions.ContainsKey(definition.Id))
            {
                throw new InvalidOperationException("重复的 PlayerRegion Key：" + definition.Id);
            }

            _definitions.Add(definition.Id, definition);
            if (!_byMap.TryGetValue(definition.MapFileName, out var list))
            {
                list = new List<PlayerRegionDefinition>();
                _byMap.Add(definition.MapFileName, list);
            }

            list.Add(definition);
        }

        public void RegisterRect(string mapFileName, string regionKey, int left, int top, int right, int bottom)
        {
            Register(new PlayerRegionDefinition(mapFileName, regionKey, new PlayerRegionRectShape(left, top, right, bottom)));
        }

        public void RegisterPolygon(string mapFileName, string regionKey, IReadOnlyList<PlayerRegionPoint> points)
        {
            Register(new PlayerRegionDefinition(mapFileName, regionKey, new PlayerRegionPolygonShape(points)));
        }

        public bool TryGet(string id, out PlayerRegionDefinition definition)
        {
            definition = null;
            if (!LogicKey.TryNormalize(id, out var normalizedId))
            {
                return false;
            }

            return _definitions.TryGetValue(normalizedId, out definition);
        }

        public IReadOnlyList<PlayerRegionDefinition> GetByMap(string mapFileName)
        {
            if (!LogicKey.TryNormalize(mapFileName, out var normalizedMap))
            {
                return Array.Empty<PlayerRegionDefinition>();
            }

            return _byMap.TryGetValue(normalizedMap, out var list)
                ? list
                : (IReadOnlyList<PlayerRegionDefinition>)Array.Empty<PlayerRegionDefinition>();
        }
    }

    public sealed class PlayerRegionEvent
    {
        public PlayerRegionEvent(
            TPlayObject player,
            string fromMapFileName,
            int fromX,
            int fromY,
            string toMapFileName,
            int toX,
            int toY,
            PlayerRegionDefinition region,
            PlayerRegionEventType eventType,
            PlayerRegionTransitionReason reason)
        {
            Player = player ?? throw new ArgumentNullException(nameof(player));
            FromMapFileName = fromMapFileName ?? string.Empty;
            FromX = fromX;
            FromY = fromY;
            ToMapFileName = toMapFileName ?? string.Empty;
            ToX = toX;
            ToY = toY;
            Region = region ?? throw new ArgumentNullException(nameof(region));
            EventType = eventType;
            Reason = reason;
        }

        public TPlayObject Player { get; }
        public string FromMapFileName { get; }
        public int FromX { get; }
        public int FromY { get; }
        public string ToMapFileName { get; }
        public int ToX { get; }
        public int ToY { get; }
        public PlayerRegionDefinition Region { get; }
        public PlayerRegionEventType EventType { get; }
        public PlayerRegionTransitionReason Reason { get; }
    }
}
