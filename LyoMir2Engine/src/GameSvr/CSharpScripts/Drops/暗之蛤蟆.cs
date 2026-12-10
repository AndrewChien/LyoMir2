using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗之蛤蟆.txt
    /// Key：Drops/暗之蛤蟆
    /// </summary>
    public sealed class Drops_暗之蛤蟆_6e9b07e8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗之蛤蟆");


            registry.Drops.Register(table);
        }
    }
}
