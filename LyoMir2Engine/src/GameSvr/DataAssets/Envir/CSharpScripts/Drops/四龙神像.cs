using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/四龙神像.txt
    /// Key：Drops/四龙神像
    /// </summary>
    public sealed class Drops_四龙神像_f1d0bfdf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/四龙神像");


            registry.Drops.Register(table);
        }
    }
}
