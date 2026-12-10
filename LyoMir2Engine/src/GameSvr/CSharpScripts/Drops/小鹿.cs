using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/小鹿.txt
    /// Key：Drops/小鹿
    /// </summary>
    public sealed class Drops_小鹿_eee0cb53 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/小鹿");


            registry.Drops.Register(table);
        }
    }
}
