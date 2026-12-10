using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱噬魂者.txt
    /// Key：Drops/地狱噬魂者
    /// </summary>
    public sealed class Drops_地狱噬魂者_499bfe3f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱噬魂者");


            registry.Drops.Register(table);
        }
    }
}
