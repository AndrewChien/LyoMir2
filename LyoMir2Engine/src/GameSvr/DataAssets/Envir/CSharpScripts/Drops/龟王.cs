using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/龟王.txt
    /// Key：Drops/龟王
    /// </summary>
    public sealed class Drops_龟王_b1cdc834 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/龟王");


            registry.Drops.Register(table);
        }
    }
}
