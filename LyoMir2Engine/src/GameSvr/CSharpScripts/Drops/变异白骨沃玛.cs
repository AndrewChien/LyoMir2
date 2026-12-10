using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异白骨沃玛.txt
    /// Key：Drops/变异白骨沃玛
    /// </summary>
    public sealed class Drops_变异白骨沃玛_8dbc161e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异白骨沃玛");


            registry.Drops.Register(table);
        }
    }
}
