using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代沃玛护卫.txt
    /// Key：Drops/古代沃玛护卫
    /// </summary>
    public sealed class Drops_古代沃玛护卫_eb2086f2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代沃玛护卫");


            registry.Drops.Register(table);
        }
    }
}
