using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/触龙神10.txt
    /// Key：Drops/触龙神10
    /// </summary>
    public sealed class Drops_触龙神10_5a8ca831 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/触龙神10");


            registry.Drops.Register(table);
        }
    }
}
