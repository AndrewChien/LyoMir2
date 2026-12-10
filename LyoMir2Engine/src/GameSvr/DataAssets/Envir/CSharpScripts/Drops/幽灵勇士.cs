using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幽灵勇士.txt
    /// Key：Drops/幽灵勇士
    /// </summary>
    public sealed class Drops_幽灵勇士_2e5c0094 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幽灵勇士");


            registry.Drops.Register(table);
        }
    }
}
