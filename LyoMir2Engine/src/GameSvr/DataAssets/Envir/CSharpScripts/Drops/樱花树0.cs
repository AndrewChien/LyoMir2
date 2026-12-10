using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/樱花树0.txt
    /// Key：Drops/樱花树0
    /// </summary>
    public sealed class Drops_樱花树0_87bbec50 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/樱花树0");


            registry.Drops.Register(table);
        }
    }
}
