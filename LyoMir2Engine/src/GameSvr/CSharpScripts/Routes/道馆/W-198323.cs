using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/道馆/W-198323.txt
    /// Key：Routes/道馆/W-198323
    /// </summary>
    public sealed class Route____W_198323_7d2216a3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/道馆/W-198323");

            route.Add(198, 323);
            route.Add(171, 350, delay: 120000);

            registry.Routes.Register(route);
        }
    }
}
