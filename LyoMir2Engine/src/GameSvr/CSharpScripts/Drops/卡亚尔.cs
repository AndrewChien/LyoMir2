using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卡亚尔.txt
    /// Key：Drops/卡亚尔
    /// </summary>
    public sealed class Drops_卡亚尔_a120bac6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卡亚尔");


            registry.Drops.Register(table);
        }
    }
}
