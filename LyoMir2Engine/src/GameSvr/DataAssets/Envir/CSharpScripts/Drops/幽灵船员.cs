using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵船员.txt
    /// Key：Drops/幽灵船员
    /// </summary>
    public sealed class Drops_幽灵船员_f52d4c41 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵船员");


            registry.Drops.Register(table);
        }
    }
}
