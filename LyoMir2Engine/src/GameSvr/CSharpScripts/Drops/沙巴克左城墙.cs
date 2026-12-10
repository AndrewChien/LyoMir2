using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沙巴克左城墙.txt
    /// Key：Drops/沙巴克左城墙
    /// </summary>
    public sealed class Drops_沙巴克左城墙_ec01ecff : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沙巴克左城墙");


            registry.Drops.Register(table);
        }
    }
}
