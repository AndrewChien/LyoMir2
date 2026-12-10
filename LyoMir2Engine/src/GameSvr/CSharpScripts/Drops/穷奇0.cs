using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/穷奇0.txt
    /// Key：Drops/穷奇0
    /// </summary>
    public sealed class Drops_穷奇0_77d61933 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/穷奇0");


            registry.Drops.Register(table);
        }
    }
}
