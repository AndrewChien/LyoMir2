using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地狱收割者.txt
    /// Key：Drops/地狱收割者
    /// </summary>
    public sealed class Drops_地狱收割者_8cde1ae5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地狱收割者");


            registry.Drops.Register(table);
        }
    }
}
