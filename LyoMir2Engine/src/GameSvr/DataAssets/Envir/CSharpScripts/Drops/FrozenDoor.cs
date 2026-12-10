using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/FrozenDoor.txt
    /// Key：Drops/FrozenDoor
    /// </summary>
    public sealed class Drops_FrozenDoor_24010804 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/FrozenDoor");


            registry.Drops.Register(table);
        }
    }
}
