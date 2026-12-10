using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雪人.txt
    /// Key：Drops/雪人
    /// </summary>
    public sealed class Drops_雪人_f2ff05d6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雪人");


            registry.Drops.Register(table);
        }
    }
}
