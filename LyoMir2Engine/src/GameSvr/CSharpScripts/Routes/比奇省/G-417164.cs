using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/比奇省/G-417164.txt
    /// Key：Routes/比奇省/G-417164
    /// </summary>
    public sealed class Route_____G_417164_4e3cf75f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/比奇省/G-417164");

            route.Add(417, 164);
            route.Add(361, 108);
            route.Add(417, 164);
            route.Add(416, 165);
            route.Add(417, 164, delay: 300000);

            registry.Routes.Register(route);
        }
    }
}
