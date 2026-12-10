using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/石魔兽.txt
    /// Key：Drops/石魔兽
    /// </summary>
    public sealed class Drops_石魔兽_c352d85c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/石魔兽");


            registry.Drops.Register(table);
        }
    }
}
