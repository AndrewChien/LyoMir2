namespace GameSvr.Scripting
{
    public sealed class RouteDefinition
    {
        public string Key { get; }
        private readonly List<RouteStep> _route = new List<RouteStep>();
        public IReadOnlyList<RouteStep> Route => _route;

        public RouteDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }

        public RouteDefinition Add(int x, int y, int delay = 0)
        {
            _route.Add(new RouteStep(x, y, delay));
            return this;
        }
    }

    public readonly struct RouteStep
    {
        public int X { get; }
        public int Y { get; }
        public int Delay { get; }

        public RouteStep(int x, int y, int delay)
        {
            X = x;
            Y = y;
            Delay = delay;
        }
    }
}
