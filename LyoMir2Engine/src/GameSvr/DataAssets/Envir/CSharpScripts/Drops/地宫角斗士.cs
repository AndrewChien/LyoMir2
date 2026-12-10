using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫角斗士.txt
    /// Key：Drops/地宫角斗士
    /// </summary>
    public sealed class Drops_地宫角斗士_5dc4c27f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫角斗士");


            registry.Drops.Register(table);
        }
    }
}
