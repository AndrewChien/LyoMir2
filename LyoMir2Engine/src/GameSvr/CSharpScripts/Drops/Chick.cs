using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Chick.txt
    /// Key：Drops/Chick
    /// </summary>
    public sealed class Drops_Chick_38b3a6db : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Chick");


            registry.Drops.Register(table);
        }
    }
}
