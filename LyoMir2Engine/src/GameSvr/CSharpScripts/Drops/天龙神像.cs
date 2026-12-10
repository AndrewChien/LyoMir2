using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天龙神像.txt
    /// Key：Drops/天龙神像
    /// </summary>
    public sealed class Drops_天龙神像_28e23e83 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天龙神像");


            registry.Drops.Register(table);
        }
    }
}
