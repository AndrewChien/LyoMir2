using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/尖啸幽灵10.txt
    /// Key：Drops/尖啸幽灵10
    /// </summary>
    public sealed class Drops_尖啸幽灵10_d7f48c8c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/尖啸幽灵10");


            registry.Drops.Register(table);
        }
    }
}
