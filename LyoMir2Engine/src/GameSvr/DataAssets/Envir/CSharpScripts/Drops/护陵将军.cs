using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/护陵将军.txt
    /// Key：Drops/护陵将军
    /// </summary>
    public sealed class Drops_护陵将军_f41d788a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/护陵将军");


            registry.Drops.Register(table);
        }
    }
}
