using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/被遗忘的地狱犬.txt
    /// Key：Drops/被遗忘的地狱犬
    /// </summary>
    public sealed class Drops_被遗忘的地狱犬_044be19b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/被遗忘的地狱犬");


            registry.Drops.Register(table);
        }
    }
}
