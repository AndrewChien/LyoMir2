using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BabyPig.txt
    /// Key：Drops/BabyPig
    /// </summary>
    public sealed class Drops_BabyPig_633aeeb0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BabyPig");


            registry.Drops.Register(table);
        }
    }
}
