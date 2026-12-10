using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/PalaceWallLeft.txt
    /// Key：Drops/PalaceWallLeft
    /// </summary>
    public sealed class Drops_PalaceWallLeft_7b297746 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/PalaceWallLeft");


            registry.Drops.Register(table);
        }
    }
}
