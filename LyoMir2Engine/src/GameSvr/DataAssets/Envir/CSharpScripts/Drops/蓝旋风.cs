using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蓝旋风.txt
    /// Key：Drops/蓝旋风
    /// </summary>
    public sealed class Drops_蓝旋风_1dda5c2f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蓝旋风");


            registry.Drops.Register(table);
        }
    }
}
