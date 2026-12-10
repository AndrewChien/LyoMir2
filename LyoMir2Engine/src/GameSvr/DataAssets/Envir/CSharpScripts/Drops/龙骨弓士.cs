using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/龙骨弓士.txt
    /// Key：Drops/龙骨弓士
    /// </summary>
    public sealed class Drops_龙骨弓士_40e20330 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/龙骨弓士");


            registry.Drops.Register(table);
        }
    }
}
