using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛护卫10.txt
    /// Key：Drops/沃玛护卫10
    /// </summary>
    public sealed class Drops_沃玛护卫10_0f8d133c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛护卫10");


            registry.Drops.Register(table);
        }
    }
}
