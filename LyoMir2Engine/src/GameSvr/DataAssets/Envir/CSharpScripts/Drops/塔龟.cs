using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/塔龟.txt
    /// Key：Drops/塔龟
    /// </summary>
    public sealed class Drops_塔龟_04d41341 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/塔龟");


            registry.Drops.Register(table);
        }
    }
}
