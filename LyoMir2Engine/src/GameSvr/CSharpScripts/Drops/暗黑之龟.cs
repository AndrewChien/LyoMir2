using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗黑之龟.txt
    /// Key：Drops/暗黑之龟
    /// </summary>
    public sealed class Drops_暗黑之龟_81207e6c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗黑之龟");


            registry.Drops.Register(table);
        }
    }
}
