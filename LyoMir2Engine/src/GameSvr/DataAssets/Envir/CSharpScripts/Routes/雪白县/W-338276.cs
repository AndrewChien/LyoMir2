using GameSvr.Scripting;

namespace LomScripts.Routes.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Routes/雪白县/W-338276.txt
    /// Key：Routes/雪白县/W-338276
    /// </summary>
    public sealed class Route_____W_338276_75324aad : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var route = new RouteDefinition("Routes/雪白县/W-338276");

            route.Add(338, 276, delay: 180000);
            route.Add(340, 278);
            route.Add(338, 280);
            route.Add(325, 264);
            route.Add(308, 265);
            route.Add(301, 258);
            route.Add(287, 258);
            route.Add(273, 272, delay: 180000);
            route.Add(271, 274);
            route.Add(275, 278);
            route.Add(289, 257);
            route.Add(298, 248);
            route.Add(314, 252);
            route.Add(338, 276);

            registry.Routes.Register(route);
        }
    }
}
