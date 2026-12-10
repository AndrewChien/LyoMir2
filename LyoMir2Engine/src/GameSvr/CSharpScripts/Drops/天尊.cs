using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天尊.txt
    /// Key：Drops/天尊
    /// </summary>
    public sealed class Drops_天尊_fd1d860a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天尊");


            registry.Drops.Register(table);
        }
    }
}
