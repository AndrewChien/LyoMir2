using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/杀厉鬼0.txt
    /// Key：Drops/杀厉鬼0
    /// </summary>
    public sealed class Drops_杀厉鬼0_8e86960c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/杀厉鬼0");


            registry.Drops.Register(table);
        }
    }
}
