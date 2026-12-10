using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/赤狐0.txt
    /// Key：Drops/赤狐0
    /// </summary>
    public sealed class Drops_赤狐0_9c1f599c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/赤狐0");


            registry.Drops.Register(table);
        }
    }
}
