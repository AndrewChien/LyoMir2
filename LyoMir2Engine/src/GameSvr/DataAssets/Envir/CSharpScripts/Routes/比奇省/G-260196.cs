using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-260196.txt
    /// Key：Routes/比奇省/G-260196
    /// </summary>
    public sealed class Route_____G_260196_8b80f916 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-260196");

            route.Add(260, 196);
            route.Add(194, 262);
            route.Add(261, 329);
            route.Add(262, 328);
            route.Add(261, 329, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
