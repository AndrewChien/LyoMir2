using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛巨魔拳.txt
    /// Key：Drops/沃玛巨魔拳
    /// </summary>
    public sealed class Drops_沃玛巨魔拳_1d908f9f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛巨魔拳");


            registry.Drops.Register(table);
        }
    }
}
