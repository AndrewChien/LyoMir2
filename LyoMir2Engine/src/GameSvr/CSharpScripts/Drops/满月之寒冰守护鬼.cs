using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之寒冰守护鬼.txt
    /// Key：Drops/满月之寒冰守护鬼
    /// </summary>
    public sealed class Drops_满月之寒冰守护鬼_8c66261d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之寒冰守护鬼");


            registry.Drops.Register(table);
        }
    }
}
