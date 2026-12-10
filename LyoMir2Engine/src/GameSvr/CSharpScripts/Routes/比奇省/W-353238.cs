using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/W-353238.txt
    /// Key：Routes/比奇省/W-353238
    /// </summary>
    public sealed class Route_____W_353238_062205a8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/W-353238");

            route.Add(353, 238);
            route.Add(390, 201);
            route.Add(393, 204);
            route.Add(356, 241);

            registry.Routes.Register(route);
        }
    }
}
