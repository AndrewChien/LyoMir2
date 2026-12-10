using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/废弃区域/W-62215.txt
    /// Key：Routes/废弃区域/W-62215
    /// </summary>
    public sealed class Route______W_62215_6132a014 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/废弃区域/W-62215");

            route.Add(62, 215);
            route.Add(53, 224);
            route.Add(43, 215);
            route.Add(29, 230);
            route.Add(47, 248);
            route.Add(71, 224);
            route.Add(62, 215);

            registry.Routes.Register(route);
        }
    }
}
