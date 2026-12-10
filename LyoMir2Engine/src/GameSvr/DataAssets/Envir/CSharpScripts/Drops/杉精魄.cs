using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/杉精魄.txt
    /// Key：Drops/杉精魄
    /// </summary>
    public sealed class Drops_杉精魄_3a726283 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/杉精魄");


            registry.Drops.Register(table);
        }
    }
}
