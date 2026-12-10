using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/爆牙虫.txt
    /// Key：Drops/爆牙虫
    /// </summary>
    public sealed class Drops_爆牙虫_5890b42d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/爆牙虫");


            registry.Drops.Register(table);
        }
    }
}
