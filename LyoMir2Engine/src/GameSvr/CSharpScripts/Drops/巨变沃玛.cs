using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨变沃玛.txt
    /// Key：Drops/巨变沃玛
    /// </summary>
    public sealed class Drops_巨变沃玛_def424a0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨变沃玛");


            registry.Drops.Register(table);
        }
    }
}
