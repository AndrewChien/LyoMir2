using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/塔龟0.txt
    /// Key：Drops/塔龟0
    /// </summary>
    public sealed class Drops_塔龟0_8cd11ccc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/塔龟0");


            registry.Drops.Register(table);
        }
    }
}
