using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/雪白县/W-315238.txt
    /// Key：Routes/雪白县/W-315238
    /// </summary>
    public sealed class Route_____W_315238_531ec6d6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/雪白县/W-315238");

            route.Add(315, 238);
            route.Add(317, 240);
            route.Add(315, 242);
            route.Add(300, 227);
            route.Add(308, 219);
            route.Add(315, 226);
            route.Add(309, 232);
            route.Add(315, 238, delay: 600000);

            registry.Routes.Register(route);
        }
    }
}
