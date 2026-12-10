using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/破天魔龙.txt
    /// Key：Drops/破天魔龙
    /// </summary>
    public sealed class Drops_破天魔龙_4dd71c8b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/破天魔龙");


            registry.Drops.Register(table);
        }
    }
}
