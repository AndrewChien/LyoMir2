using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/圣术士.txt
    /// Key：Drops/圣术士
    /// </summary>
    public sealed class Drops_圣术士_f8b4b0a9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/圣术士");


            registry.Drops.Register(table);
        }
    }
}
