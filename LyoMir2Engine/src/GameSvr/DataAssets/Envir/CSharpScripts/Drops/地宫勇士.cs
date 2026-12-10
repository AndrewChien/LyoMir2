using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地宫勇士.txt
    /// Key：Drops/地宫勇士
    /// </summary>
    public sealed class Drops_地宫勇士_3495fa7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地宫勇士");


            registry.Drops.Register(table);
        }
    }
}
