using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异的修炼刺客.txt
    /// Key：Drops/变异的修炼刺客
    /// </summary>
    public sealed class Drops_变异的修炼刺客_20dd2640 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异的修炼刺客");


            registry.Drops.Register(table);
        }
    }
}
