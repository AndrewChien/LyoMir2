using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/长枪猫卫.txt
    /// Key：Drops/长枪猫卫
    /// </summary>
    public sealed class Drops_长枪猫卫_a3843bc3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/长枪猫卫");


            registry.Drops.Register(table);
        }
    }
}
