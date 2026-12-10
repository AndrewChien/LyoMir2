using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨型沃玛0.txt
    /// Key：Drops/巨型沃玛0
    /// </summary>
    public sealed class Drops_巨型沃玛0_2b5d45bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨型沃玛0");


            registry.Drops.Register(table);
        }
    }
}
