using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/潘夜岛/W-149309.txt
    /// Key：Routes/潘夜岛/W-149309
    /// </summary>
    public sealed class Route_____W_149309_7183b3e2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/潘夜岛/W-149309");

            route.Add(149, 309);
            route.Add(167, 327);

            registry.Routes.Register(route);
        }
    }
}
