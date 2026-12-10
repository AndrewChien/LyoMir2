using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/灵猫武士.txt
    /// Key：Drops/灵猫武士
    /// </summary>
    public sealed class Drops_灵猫武士_88713318 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/灵猫武士");


            registry.Drops.Register(table);
        }
    }
}
