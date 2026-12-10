using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/青神石魔0.txt
    /// Key：Drops/青神石魔0
    /// </summary>
    public sealed class Drops_青神石魔0_2d8ee31f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/青神石魔0");


            registry.Drops.Register(table);
        }
    }
}
