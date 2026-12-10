using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红角鹿1.txt
    /// Key：Drops/红角鹿1
    /// </summary>
    public sealed class Drops_红角鹿1_bfba4be1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红角鹿1");


            registry.Drops.Register(table);
        }
    }
}
