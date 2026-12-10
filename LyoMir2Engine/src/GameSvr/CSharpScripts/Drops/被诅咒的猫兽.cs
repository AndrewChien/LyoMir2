using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被诅咒的猫兽.txt
    /// Key：Drops/被诅咒的猫兽
    /// </summary>
    public sealed class Drops_被诅咒的猫兽_299e3988 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被诅咒的猫兽");


            registry.Drops.Register(table);
        }
    }
}
