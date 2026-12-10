using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/道馆/W-208289.txt
    /// Key：Routes/道馆/W-208289
    /// </summary>
    public sealed class Route____W_208289_c76db96c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/道馆/W-208289");

            route.Add(208, 289);
            route.Add(225, 272, delay: 120000);

            registry.Routes.Register(route);
        }
    }
}
