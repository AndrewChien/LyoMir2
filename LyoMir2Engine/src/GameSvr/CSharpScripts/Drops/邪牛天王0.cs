using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/邪牛天王0.txt
    /// Key：Drops/邪牛天王0
    /// </summary>
    public sealed class Drops_邪牛天王0_f5b9ba7f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/邪牛天王0");


            registry.Drops.Register(table);
        }
    }
}
