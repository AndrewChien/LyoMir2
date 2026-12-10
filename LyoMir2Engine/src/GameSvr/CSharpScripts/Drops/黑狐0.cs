using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/黑狐0.txt
    /// Key：Drops/黑狐0
    /// </summary>
    public sealed class Drops_黑狐0_5e7464fd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/黑狐0");


            registry.Drops.Register(table);
        }
    }
}
