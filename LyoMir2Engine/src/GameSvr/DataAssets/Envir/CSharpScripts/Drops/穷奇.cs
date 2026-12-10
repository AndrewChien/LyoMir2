using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/穷奇.txt
    /// Key：Drops/穷奇
    /// </summary>
    public sealed class Drops_穷奇_f306d9fd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/穷奇");


            registry.Drops.Register(table);
        }
    }
}
