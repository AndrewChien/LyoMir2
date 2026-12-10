using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/太古兽.txt
    /// Key：Drops/太古兽
    /// </summary>
    public sealed class Drops_太古兽_2045baad : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/太古兽");


            registry.Drops.Register(table);
        }
    }
}
