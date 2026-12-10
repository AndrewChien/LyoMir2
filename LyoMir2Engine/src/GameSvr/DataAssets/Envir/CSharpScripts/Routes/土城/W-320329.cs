using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/土城/W-320329.txt
    /// Key：Routes/土城/W-320329
    /// </summary>
    public sealed class Route____W_320329_d99cbdf9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/土城/W-320329");

            route.Add(320, 329);
            route.Add(304, 314);
            route.Add(288, 330);
            route.Add(303, 346);

            registry.Routes.Register(route);
        }
    }
}
