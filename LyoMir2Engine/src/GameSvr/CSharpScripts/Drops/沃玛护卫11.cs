using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛护卫11.txt
    /// Key：Drops/沃玛护卫11
    /// </summary>
    public sealed class Drops_沃玛护卫11_eeeed3fc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛护卫11");


            registry.Drops.Register(table);
        }
    }
}
