using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰柱.txt
    /// Key：Drops/冰柱
    /// </summary>
    public sealed class Drops_冰柱_8517b654 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰柱");


            registry.Drops.Register(table);
        }
    }
}
