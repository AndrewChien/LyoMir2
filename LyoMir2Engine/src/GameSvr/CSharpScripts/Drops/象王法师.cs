using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/象王法师.txt
    /// Key：Drops/象王法师
    /// </summary>
    public sealed class Drops_象王法师_fdb5bf8e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/象王法师");


            registry.Drops.Register(table);
        }
    }
}
