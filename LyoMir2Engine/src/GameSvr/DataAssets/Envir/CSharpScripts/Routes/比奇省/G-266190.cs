using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-266190.txt
    /// Key：Routes/比奇省/G-266190
    /// </summary>
    public sealed class Route_____G_266190_cd8b95ae : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-266190");

            route.Add(266, 190);
            route.Add(344, 112);
            route.Add(266, 190);
            route.Add(267, 191);
            route.Add(266, 190, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
