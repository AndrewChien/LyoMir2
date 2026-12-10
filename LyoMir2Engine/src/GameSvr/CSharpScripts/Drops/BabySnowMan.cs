using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BabySnowMan.txt
    /// Key：Drops/BabySnowMan
    /// </summary>
    public sealed class Drops_BabySnowMan_550c6196 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BabySnowMan");


            registry.Drops.Register(table);
        }
    }
}
