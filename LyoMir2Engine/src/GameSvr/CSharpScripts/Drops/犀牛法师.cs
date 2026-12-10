using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/犀牛法师.txt
    /// Key：Drops/犀牛法师
    /// </summary>
    public sealed class Drops_犀牛法师_3092ca1a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/犀牛法师");


            registry.Drops.Register(table);
        }
    }
}
