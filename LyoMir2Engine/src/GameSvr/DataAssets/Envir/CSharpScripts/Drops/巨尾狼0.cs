using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨尾狼0.txt
    /// Key：Drops/巨尾狼0
    /// </summary>
    public sealed class Drops_巨尾狼0_4883b13f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨尾狼0");


            registry.Drops.Register(table);
        }
    }
}
