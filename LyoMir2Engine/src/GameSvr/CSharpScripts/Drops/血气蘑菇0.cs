using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/血气蘑菇0.txt
    /// Key：Drops/血气蘑菇0
    /// </summary>
    public sealed class Drops_血气蘑菇0_6ed6d4ca : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/血气蘑菇0");


            registry.Drops.Register(table);
        }
    }
}
