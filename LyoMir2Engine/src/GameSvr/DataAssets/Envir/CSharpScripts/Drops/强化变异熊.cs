using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/强化变异熊.txt
    /// Key：Drops/强化变异熊
    /// </summary>
    public sealed class Drops_强化变异熊_98719420 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/强化变异熊");


            registry.Drops.Register(table);
        }
    }
}
