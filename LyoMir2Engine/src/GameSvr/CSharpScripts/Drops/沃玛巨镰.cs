using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛巨镰.txt
    /// Key：Drops/沃玛巨镰
    /// </summary>
    public sealed class Drops_沃玛巨镰_37f56940 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛巨镰");


            registry.Drops.Register(table);
        }
    }
}
