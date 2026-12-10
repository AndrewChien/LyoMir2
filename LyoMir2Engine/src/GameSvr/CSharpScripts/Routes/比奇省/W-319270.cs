using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/W-319270.txt
    /// Key：Routes/比奇省/W-319270
    /// </summary>
    public sealed class Route_____W_319270_5d15d1ac : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/W-319270");

            route.Add(319, 270, delay: 2000);
            route.Add(290, 299, delay: 2000);
            route.Add(295, 304, delay: 2000);
            route.Add(324, 275, delay: 2000);

            registry.Routes.Register(route);
        }
    }
}
