using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/马灵3.txt
    /// Key：Drops/马灵3
    /// </summary>
    public sealed class Drops_马灵3_9e2ac953 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/马灵3");


            registry.Drops.Register(table);
        }
    }
}
