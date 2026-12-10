using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沼玄武.txt
    /// Key：Drops/沼玄武
    /// </summary>
    public sealed class Drops_沼玄武_4692e52c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沼玄武");


            registry.Drops.Register(table);
        }
    }
}
