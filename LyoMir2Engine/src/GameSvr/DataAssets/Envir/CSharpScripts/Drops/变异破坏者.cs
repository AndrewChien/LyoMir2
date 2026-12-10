using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异破坏者.txt
    /// Key：Drops/变异破坏者
    /// </summary>
    public sealed class Drops_变异破坏者_c217d583 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异破坏者");


            registry.Drops.Register(table);
        }
    }
}
