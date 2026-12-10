using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/攻城车1.txt
    /// Key：Drops/攻城车1
    /// </summary>
    public sealed class Drops_攻城车1_db342b53 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/攻城车1");


            registry.Drops.Register(table);
        }
    }
}
