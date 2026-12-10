using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猩猩国王0.txt
    /// Key：Drops/猩猩国王0
    /// </summary>
    public sealed class Drops_猩猩国王0_26553316 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猩猩国王0");


            registry.Drops.Register(table);
        }
    }
}
