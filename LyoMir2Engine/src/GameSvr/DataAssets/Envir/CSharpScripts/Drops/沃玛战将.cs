using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛战将.txt
    /// Key：Drops/沃玛战将
    /// </summary>
    public sealed class Drops_沃玛战将_f5dc75a8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛战将");


            registry.Drops.Register(table);
        }
    }
}
