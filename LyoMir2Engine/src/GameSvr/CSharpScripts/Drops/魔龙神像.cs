using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔龙神像.txt
    /// Key：Drops/魔龙神像
    /// </summary>
    public sealed class Drops_魔龙神像_943ed880 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔龙神像");


            registry.Drops.Register(table);
        }
    }
}
