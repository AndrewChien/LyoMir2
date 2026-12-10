using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/SunStone.txt
    /// Key：Drops/SunStone
    /// </summary>
    public sealed class Drops_SunStone_ee86950e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/SunStone");


            registry.Drops.Register(table);
        }
    }
}
