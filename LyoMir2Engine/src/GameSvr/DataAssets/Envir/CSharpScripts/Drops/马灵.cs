using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/马灵.txt
    /// Key：Drops/马灵
    /// </summary>
    public sealed class Drops_马灵_95f17858 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/马灵");


            registry.Drops.Register(table);
        }
    }
}
