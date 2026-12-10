using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黄沙0.txt
    /// Key：Drops/黄沙0
    /// </summary>
    public sealed class Drops_黄沙0_6905b7e3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黄沙0");


            registry.Drops.Register(table);
        }
    }
}
