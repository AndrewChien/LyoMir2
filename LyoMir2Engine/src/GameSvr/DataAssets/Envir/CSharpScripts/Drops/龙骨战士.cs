using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/龙骨战士.txt
    /// Key：Drops/龙骨战士
    /// </summary>
    public sealed class Drops_龙骨战士_1768e96e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/龙骨战士");


            registry.Drops.Register(table);
        }
    }
}
