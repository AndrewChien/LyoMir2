using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/度量宫法师.txt
    /// Key：Drops/度量宫法师
    /// </summary>
    public sealed class Drops_度量宫法师_eb1497aa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/度量宫法师");


            registry.Drops.Register(table);
        }
    }
}
