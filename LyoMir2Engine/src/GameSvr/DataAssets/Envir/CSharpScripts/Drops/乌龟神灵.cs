using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/乌龟神灵.txt
    /// Key：Drops/乌龟神灵
    /// </summary>
    public sealed class Drops_乌龟神灵_ef8959ae : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/乌龟神灵");


            registry.Drops.Register(table);
        }
    }
}
