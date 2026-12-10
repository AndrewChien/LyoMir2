using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛巨魔拳0.txt
    /// Key：Drops/沃玛巨魔拳0
    /// </summary>
    public sealed class Drops_沃玛巨魔拳0_23e33a4e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛巨魔拳0");


            registry.Drops.Register(table);
        }
    }
}
