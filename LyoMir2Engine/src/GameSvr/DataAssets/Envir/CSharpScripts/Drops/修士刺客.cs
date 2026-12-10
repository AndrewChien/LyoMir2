using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/修士刺客.txt
    /// Key：Drops/修士刺客
    /// </summary>
    public sealed class Drops_修士刺客_6071aeb3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/修士刺客");


            registry.Drops.Register(table);
        }
    }
}
