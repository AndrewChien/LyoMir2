using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/金钱豹.txt
    /// Key：Drops/金钱豹
    /// </summary>
    public sealed class Drops_金钱豹_293985fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/金钱豹");


            registry.Drops.Register(table);
        }
    }
}
