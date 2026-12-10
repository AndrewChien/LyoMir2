using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵勇士0.txt
    /// Key：Drops/幽灵勇士0
    /// </summary>
    public sealed class Drops_幽灵勇士0_89a46a1c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵勇士0");


            registry.Drops.Register(table);
        }
    }
}
