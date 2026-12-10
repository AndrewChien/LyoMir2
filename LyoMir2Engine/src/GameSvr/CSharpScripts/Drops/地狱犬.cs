using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱犬.txt
    /// Key：Drops/地狱犬
    /// </summary>
    public sealed class Drops_地狱犬_0b881f18 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱犬");


            registry.Drops.Register(table);
        }
    }
}
