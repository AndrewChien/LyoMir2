using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/马灵2.txt
    /// Key：Drops/马灵2
    /// </summary>
    public sealed class Drops_马灵2_1a8c313a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/马灵2");


            registry.Drops.Register(table);
        }
    }
}
