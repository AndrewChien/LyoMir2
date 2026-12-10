using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/W-320249.txt
    /// Key：Routes/比奇省/W-320249
    /// </summary>
    public sealed class Route_____W_320249_e6f16b82 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/W-320249");

            route.Add(320, 249);
            route.Add(293, 222);
            route.Add(288, 227);
            route.Add(315, 254);

            registry.Routes.Register(route);
        }
    }
}
