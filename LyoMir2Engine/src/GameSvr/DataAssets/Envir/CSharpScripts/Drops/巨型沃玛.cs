using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型沃玛.txt
    /// Key：Drops/巨型沃玛
    /// </summary>
    public sealed class Drops_巨型沃玛_b4fcb462 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型沃玛");


            registry.Drops.Register(table);
        }
    }
}
