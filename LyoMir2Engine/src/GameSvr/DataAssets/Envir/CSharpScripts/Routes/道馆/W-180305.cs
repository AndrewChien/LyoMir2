using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/道馆/W-180305.txt
    /// Key：Routes/道馆/W-180305
    /// </summary>
    public sealed class Route____W_180305_0af26e6e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/道馆/W-180305");

            route.Add(180, 305, delay: 120000);
            route.Add(152, 333);

            registry.Routes.Register(route);
        }
    }
}
