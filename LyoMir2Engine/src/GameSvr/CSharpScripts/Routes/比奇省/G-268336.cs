using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-268336.txt
    /// Key：Routes/比奇省/G-268336
    /// </summary>
    public sealed class Route_____G_268336_8cd8a358 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-268336");

            route.Add(268, 336);
            route.Add(324, 392);
            route.Add(268, 336);
            route.Add(269, 335);
            route.Add(268, 336, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
