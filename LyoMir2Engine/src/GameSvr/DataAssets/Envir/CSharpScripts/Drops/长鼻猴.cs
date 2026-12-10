using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/长鼻猴.txt
    /// Key：Drops/长鼻猴
    /// </summary>
    public sealed class Drops_长鼻猴_aabcf086 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/长鼻猴");


            registry.Drops.Register(table);
        }
    }
}
