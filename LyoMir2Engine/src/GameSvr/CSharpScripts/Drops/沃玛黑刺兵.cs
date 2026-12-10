using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛黑刺兵.txt
    /// Key：Drops/沃玛黑刺兵
    /// </summary>
    public sealed class Drops_沃玛黑刺兵_d8f7bdda : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛黑刺兵");


            registry.Drops.Register(table);
        }
    }
}
