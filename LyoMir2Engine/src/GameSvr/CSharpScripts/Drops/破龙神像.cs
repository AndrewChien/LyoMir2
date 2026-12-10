using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/破龙神像.txt
    /// Key：Drops/破龙神像
    /// </summary>
    public sealed class Drops_破龙神像_3f619332 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/破龙神像");


            registry.Drops.Register(table);
        }
    }
}
