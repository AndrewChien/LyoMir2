using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛魔兵.txt
    /// Key：Drops/沃玛魔兵
    /// </summary>
    public sealed class Drops_沃玛魔兵_d0f0d184 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛魔兵");


            registry.Drops.Register(table);
        }
    }
}
