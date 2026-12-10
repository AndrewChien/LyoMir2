using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/攻城车2.txt
    /// Key：Drops/攻城车2
    /// </summary>
    public sealed class Drops_攻城车2_69da55b2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/攻城车2");


            registry.Drops.Register(table);
        }
    }
}
