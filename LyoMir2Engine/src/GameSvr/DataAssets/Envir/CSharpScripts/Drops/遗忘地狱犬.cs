using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/遗忘地狱犬.txt
    /// Key：Drops/遗忘地狱犬
    /// </summary>
    public sealed class Drops_遗忘地狱犬_3689c701 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/遗忘地狱犬");


            registry.Drops.Register(table);
        }
    }
}
