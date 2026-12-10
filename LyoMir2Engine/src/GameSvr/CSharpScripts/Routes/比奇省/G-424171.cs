using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-424171.txt
    /// Key：Routes/比奇省/G-424171
    /// </summary>
    public sealed class Route_____G_424171_b27fa386 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-424171");

            route.Add(424, 171);
            route.Add(495, 243);
            route.Add(404, 334);
            route.Add(403, 333);
            route.Add(404, 334, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
