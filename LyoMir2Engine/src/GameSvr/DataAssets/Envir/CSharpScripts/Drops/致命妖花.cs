using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/致命妖花.txt
    /// Key：Drops/致命妖花
    /// </summary>
    public sealed class Drops_致命妖花_60fc81a8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/致命妖花");


            registry.Drops.Register(table);
        }
    }
}
