using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/水龙10.txt
    /// Key：Drops/水龙10
    /// </summary>
    public sealed class Drops_水龙10_7c096ebe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/水龙10");


            registry.Drops.Register(table);
        }
    }
}
