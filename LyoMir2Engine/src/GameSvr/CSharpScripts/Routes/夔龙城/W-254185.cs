using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/夔龙城/W-254185.txt
    /// Key：Routes/夔龙城/W-254185
    /// </summary>
    public sealed class Route_____W_254185_bb79a1a3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/夔龙城/W-254185");

            route.Add(254, 185);
            route.Add(206, 233);
            route.Add(199, 226);
            route.Add(204, 221);
            route.Add(211, 228);
            route.Add(254, 185);

            registry.Routes.Register(route);
        }
    }
}
