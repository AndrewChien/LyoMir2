using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-398341.txt
    /// Key：Routes/比奇省/G-398341
    /// </summary>
    public sealed class Route_____G_398341_9758a19d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-398341");

            route.Add(398, 341);
            route.Add(352, 388);
            route.Add(398, 341);
            route.Add(397, 340);
            route.Add(398, 341, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
