using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/杀厉鬼.txt
    /// Key：Drops/杀厉鬼
    /// </summary>
    public sealed class Drops_杀厉鬼_90536db6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/杀厉鬼");


            registry.Drops.Register(table);
        }
    }
}
