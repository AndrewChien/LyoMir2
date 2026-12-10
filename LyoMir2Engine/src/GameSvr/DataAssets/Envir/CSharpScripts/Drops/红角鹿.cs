using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红角鹿.txt
    /// Key：Drops/红角鹿
    /// </summary>
    public sealed class Drops_红角鹿_f76b1702 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红角鹿");


            registry.Drops.Register(table);
        }
    }
}
