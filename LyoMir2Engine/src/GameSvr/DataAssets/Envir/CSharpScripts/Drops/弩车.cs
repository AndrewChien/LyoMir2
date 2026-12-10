using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弩车.txt
    /// Key：Drops/弩车
    /// </summary>
    public sealed class Drops_弩车_57076cc3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弩车");


            registry.Drops.Register(table);
        }
    }
}
