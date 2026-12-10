using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/机关车.txt
    /// Key：Drops/机关车
    /// </summary>
    public sealed class Drops_机关车_a4f7fb3e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/机关车");


            registry.Drops.Register(table);
        }
    }
}
