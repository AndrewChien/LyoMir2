using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/陵庙刀卫.txt
    /// Key：Drops/陵庙刀卫
    /// </summary>
    public sealed class Drops_陵庙刀卫_8be84e66 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/陵庙刀卫");


            registry.Drops.Register(table);
        }
    }
}
