using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/DragonItem.txt
    /// Key：Drops/DragonItem
    /// </summary>
    public sealed class Drops_DragonItem_a5702520 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/DragonItem");


            registry.Drops.Register(table);
        }
    }
}
