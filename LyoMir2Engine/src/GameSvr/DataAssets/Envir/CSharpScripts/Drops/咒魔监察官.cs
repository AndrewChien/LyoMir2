using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔监察官.txt
    /// Key：Drops/咒魔监察官
    /// </summary>
    public sealed class Drops_咒魔监察官_fc03bcae : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔监察官");


            registry.Drops.Register(table);
        }
    }
}
