using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪原猿人.txt
    /// Key：Drops/雪原猿人
    /// </summary>
    public sealed class Drops_雪原猿人_cdab5ac8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪原猿人");


            registry.Drops.Register(table);
        }
    }
}
