using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天月.txt
    /// Key：Drops/天月
    /// </summary>
    public sealed class Drops_天月_9f0c5193 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天月");


            registry.Drops.Register(table);
        }
    }
}
