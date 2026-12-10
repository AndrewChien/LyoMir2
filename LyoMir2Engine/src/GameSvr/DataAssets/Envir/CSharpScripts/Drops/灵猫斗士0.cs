using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/灵猫斗士0.txt
    /// Key：Drops/灵猫斗士0
    /// </summary>
    public sealed class Drops_灵猫斗士0_27e94ff4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/灵猫斗士0");


            registry.Drops.Register(table);
        }
    }
}
