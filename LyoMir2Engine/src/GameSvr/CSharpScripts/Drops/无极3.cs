using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/无极3.txt
    /// Key：Drops/无极3
    /// </summary>
    public sealed class Drops_无极3_1a69cc63 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/无极3");


            registry.Drops.Register(table);
        }
    }
}
