using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/夔龙城/W-250232.txt
    /// Key：Routes/夔龙城/W-250232
    /// </summary>
    public sealed class Route_____W_250232_5906f4a3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/夔龙城/W-250232");

            route.Add(250, 232);
            route.Add(229, 211);

            registry.Routes.Register(route);
        }
    }
}
