using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/可怕的利奇.txt
    /// Key：Drops/可怕的利奇
    /// </summary>
    public sealed class Drops_可怕的利奇_67083e4e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/可怕的利奇");


            registry.Drops.Register(table);
        }
    }
}
