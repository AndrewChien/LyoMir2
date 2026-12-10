using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/MoonStone.txt
    /// Key：Drops/MoonStone
    /// </summary>
    public sealed class Drops_MoonStone_4b491c5d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/MoonStone");


            registry.Drops.Register(table);
        }
    }
}
