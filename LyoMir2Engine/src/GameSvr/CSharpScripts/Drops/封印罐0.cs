using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/封印罐0.txt
    /// Key：Drops/封印罐0
    /// </summary>
    public sealed class Drops_封印罐0_b4f42fbe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/封印罐0");


            registry.Drops.Register(table);
        }
    }
}
