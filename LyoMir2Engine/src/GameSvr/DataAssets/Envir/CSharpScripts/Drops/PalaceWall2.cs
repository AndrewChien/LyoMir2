using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/PalaceWall2.txt
    /// Key：Drops/PalaceWall2
    /// </summary>
    public sealed class Drops_PalaceWall2_de917d62 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/PalaceWall2");


            registry.Drops.Register(table);
        }
    }
}
