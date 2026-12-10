using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/投石车.txt
    /// Key：Drops/投石车
    /// </summary>
    public sealed class Drops_投石车_727d9193 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/投石车");


            registry.Drops.Register(table);
        }
    }
}
