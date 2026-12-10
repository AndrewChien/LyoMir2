using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/灵猫武士0.txt
    /// Key：Drops/灵猫武士0
    /// </summary>
    public sealed class Drops_灵猫武士0_92e416d4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/灵猫武士0");


            registry.Drops.Register(table);
        }
    }
}
