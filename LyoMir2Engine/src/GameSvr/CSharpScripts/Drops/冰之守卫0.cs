using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰之守卫0.txt
    /// Key：Drops/冰之守卫0
    /// </summary>
    public sealed class Drops_冰之守卫0_417fd27f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰之守卫0");


            registry.Drops.Register(table);
        }
    }
}
