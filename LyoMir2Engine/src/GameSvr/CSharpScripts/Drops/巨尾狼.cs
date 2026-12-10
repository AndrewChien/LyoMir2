using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨尾狼.txt
    /// Key：Drops/巨尾狼
    /// </summary>
    public sealed class Drops_巨尾狼_0396f242 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨尾狼");


            registry.Drops.Register(table);
        }
    }
}
