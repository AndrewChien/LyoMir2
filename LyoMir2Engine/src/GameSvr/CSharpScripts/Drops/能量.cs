using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/能量.txt
    /// Key：Drops/能量
    /// </summary>
    public sealed class Drops_能量_b4f6f244 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/能量");


            registry.Drops.Register(table);
        }
    }
}
