using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族掠夺者.txt
    /// Key：Drops/毒妖族掠夺者
    /// </summary>
    public sealed class Drops_毒妖族掠夺者_626d9c39 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族掠夺者");


            registry.Drops.Register(table);
        }
    }
}
