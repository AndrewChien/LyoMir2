using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弓箭护卫.txt
    /// Key：Drops/弓箭护卫
    /// </summary>
    public sealed class Drops_弓箭护卫_7e5f3b6c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弓箭护卫");


            registry.Drops.Register(table);
        }
    }
}
