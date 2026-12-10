using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗之洞蛆.txt
    /// Key：Drops/暗之洞蛆
    /// </summary>
    public sealed class Drops_暗之洞蛆_1d770d6c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗之洞蛆");


            registry.Drops.Register(table);
        }
    }
}
