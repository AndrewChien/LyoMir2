using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/PalaceWall1.txt
    /// Key：Drops/PalaceWall1
    /// </summary>
    public sealed class Drops_PalaceWall1_bbb2000b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/PalaceWall1");


            registry.Drops.Register(table);
        }
    }
}
