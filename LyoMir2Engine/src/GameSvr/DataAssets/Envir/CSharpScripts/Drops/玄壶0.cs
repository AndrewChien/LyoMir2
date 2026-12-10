using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/玄壶0.txt
    /// Key：Drops/玄壶0
    /// </summary>
    public sealed class Drops_玄壶0_2785ca0d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/玄壶0");


            registry.Drops.Register(table);
        }
    }
}
