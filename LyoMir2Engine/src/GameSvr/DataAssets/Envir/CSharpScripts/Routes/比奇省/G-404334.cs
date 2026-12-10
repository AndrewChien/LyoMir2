using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-404334.txt
    /// Key：Routes/比奇省/G-404334
    /// </summary>
    public sealed class Route_____G_404334_d9df9d51 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-404334");

            route.Add(404, 334);
            route.Add(495, 243);
            route.Add(424, 171);
            route.Add(423, 172);
            route.Add(424, 171, delay: 300000);
            route.Add(424, 171);
            route.Add(495, 243);
            route.Add(404, 334);
            route.Add(403, 333);
            route.Add(404, 334, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
