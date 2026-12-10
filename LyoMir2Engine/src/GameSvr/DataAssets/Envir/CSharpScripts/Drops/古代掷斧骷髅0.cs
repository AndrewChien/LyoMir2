using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代掷斧骷髅0.txt
    /// Key：Drops/古代掷斧骷髅0
    /// </summary>
    public sealed class Drops_古代掷斧骷髅0_136bbd3c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代掷斧骷髅0");


            registry.Drops.Register(table);
        }
    }
}
