using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙巴克墙.txt
    /// Key：Drops/沙巴克墙
    /// </summary>
    public sealed class Drops_沙巴克墙_2ae99dc0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙巴克墙");


            registry.Drops.Register(table);
        }
    }
}
