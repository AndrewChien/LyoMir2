using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/猩猩国王.txt
    /// Key：Drops/猩猩国王
    /// </summary>
    public sealed class Drops_猩猩国王_a9c33b8c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/猩猩国王");


            registry.Drops.Register(table);
        }
    }
}
