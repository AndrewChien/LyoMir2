using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/血气蘑菇.txt
    /// Key：Drops/血气蘑菇
    /// </summary>
    public sealed class Drops_血气蘑菇_b8bf653c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/血气蘑菇");


            registry.Drops.Register(table);
        }
    }
}
