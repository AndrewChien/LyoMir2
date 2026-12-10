using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/夔龙城南城门.txt
    /// Key：Drops/夔龙城南城门
    /// </summary>
    public sealed class Drops_夔龙城南城门_34f3cf4e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/夔龙城南城门");


            registry.Drops.Register(table);
        }
    }
}
