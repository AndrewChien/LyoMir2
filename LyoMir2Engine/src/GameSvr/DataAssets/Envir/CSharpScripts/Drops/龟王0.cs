using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/龟王0.txt
    /// Key：Drops/龟王0
    /// </summary>
    public sealed class Drops_龟王0_3cd18d91 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/龟王0");


            registry.Drops.Register(table);
        }
    }
}
