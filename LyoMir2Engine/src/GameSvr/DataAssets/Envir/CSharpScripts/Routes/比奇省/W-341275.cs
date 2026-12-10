using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/W-341275.txt
    /// Key：Routes/比奇省/W-341275
    /// </summary>
    public sealed class Route_____W_341275_2f8065a5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/W-341275");

            route.Add(341, 275);
            route.Add(368, 302);
            route.Add(363, 307);
            route.Add(336, 280);

            registry.Routes.Register(route);
        }
    }
}
