using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/幻影火虎.txt
    /// Key：Drops/幻影火虎
    /// </summary>
    public sealed class Drops_幻影火虎_3c1a56a3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/幻影火虎");


            registry.Drops.Register(table);
        }
    }
}
