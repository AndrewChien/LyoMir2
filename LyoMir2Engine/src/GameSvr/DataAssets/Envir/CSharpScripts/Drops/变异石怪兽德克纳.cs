using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异石怪兽德克纳.txt
    /// Key：Drops/变异石怪兽德克纳
    /// </summary>
    public sealed class Drops_变异石怪兽德克纳_3df3ad80 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异石怪兽德克纳");


            registry.Drops.Register(table);
        }
    }
}
