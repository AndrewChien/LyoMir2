using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/DragonBaby.txt
    /// Key：Drops/DragonBaby
    /// </summary>
    public sealed class Drops_DragonBaby_392c1513 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/DragonBaby");


            registry.Drops.Register(table);
        }
    }
}
