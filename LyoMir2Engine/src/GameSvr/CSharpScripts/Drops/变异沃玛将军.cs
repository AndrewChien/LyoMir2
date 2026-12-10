using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异沃玛将军.txt
    /// Key：Drops/变异沃玛将军
    /// </summary>
    public sealed class Drops_变异沃玛将军_f9c3bbc2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异沃玛将军");


            registry.Drops.Register(table);
        }
    }
}
