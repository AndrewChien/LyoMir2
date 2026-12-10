using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/潘夜岛/W-165353.txt
    /// Key：Routes/潘夜岛/W-165353
    /// </summary>
    public sealed class Route_____W_165353_78b91c65 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/潘夜岛/W-165353");

            route.Add(165, 353);
            route.Add(124, 312);

            registry.Routes.Register(route);
        }
    }
}
