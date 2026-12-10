using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/沃玛森林/W-326094.txt
    /// Key：Routes/沃玛森林/W-326094
    /// </summary>
    public sealed class Route______W_326094_07d611c0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/沃玛森林/W-326094");

            route.Add(326, 94);
            route.Add(337, 83);
            route.Add(324, 70);
            route.Add(314, 79);
            route.Add(302, 71);
            route.Add(289, 84);
            route.Add(311, 105);
            route.Add(326, 94);

            registry.Routes.Register(route);
        }
    }
}
