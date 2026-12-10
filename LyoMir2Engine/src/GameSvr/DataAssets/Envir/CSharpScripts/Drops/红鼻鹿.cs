using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/红鼻鹿.txt
    /// Key：Drops/红鼻鹿
    /// </summary>
    public sealed class Drops_红鼻鹿_02051ce1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/红鼻鹿");


            registry.Drops.Register(table);
        }
    }
}
