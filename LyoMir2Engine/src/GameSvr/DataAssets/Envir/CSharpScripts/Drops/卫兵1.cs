using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫兵1.txt
    /// Key：Drops/卫兵1
    /// </summary>
    public sealed class Drops_卫兵1_67bfcdb1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫兵1");


            registry.Drops.Register(table);
        }
    }
}
