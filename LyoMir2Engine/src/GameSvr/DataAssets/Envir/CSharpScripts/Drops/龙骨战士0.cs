using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/龙骨战士0.txt
    /// Key：Drops/龙骨战士0
    /// </summary>
    public sealed class Drops_龙骨战士0_60e6597f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/龙骨战士0");


            registry.Drops.Register(table);
        }
    }
}
