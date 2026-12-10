using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BabyMonkey.txt
    /// Key：Drops/BabyMonkey
    /// </summary>
    public sealed class Drops_BabyMonkey_d51b2a16 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BabyMonkey");


            registry.Drops.Register(table);
        }
    }
}
