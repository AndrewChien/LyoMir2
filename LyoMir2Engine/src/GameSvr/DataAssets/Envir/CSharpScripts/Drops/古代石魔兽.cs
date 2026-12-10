using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代石魔兽.txt
    /// Key：Drops/古代石魔兽
    /// </summary>
    public sealed class Drops_古代石魔兽_44af5ec0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代石魔兽");


            registry.Drops.Register(table);
        }
    }
}
