using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/马灵1.txt
    /// Key：Drops/马灵1
    /// </summary>
    public sealed class Drops_马灵1_20c96c66 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/马灵1");


            registry.Drops.Register(table);
        }
    }
}
