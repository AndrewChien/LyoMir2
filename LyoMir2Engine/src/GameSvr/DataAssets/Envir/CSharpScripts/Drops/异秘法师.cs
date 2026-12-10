using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘法师.txt
    /// Key：Drops/异秘法师
    /// </summary>
    public sealed class Drops_异秘法师_641b8e49 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘法师");


            registry.Drops.Register(table);
        }
    }
}
