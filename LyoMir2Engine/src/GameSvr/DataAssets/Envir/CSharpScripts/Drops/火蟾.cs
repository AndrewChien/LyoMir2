using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/火蟾.txt
    /// Key：Drops/火蟾
    /// </summary>
    public sealed class Drops_火蟾_d3183de9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/火蟾");


            registry.Drops.Register(table);
        }
    }
}
