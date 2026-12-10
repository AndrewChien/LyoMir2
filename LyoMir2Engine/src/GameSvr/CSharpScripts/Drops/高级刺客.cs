using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/高级刺客.txt
    /// Key：Drops/高级刺客
    /// </summary>
    public sealed class Drops_高级刺客_a369df67 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/高级刺客");


            registry.Drops.Register(table);
        }
    }
}
