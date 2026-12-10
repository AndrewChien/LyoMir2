using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BabyDragon.txt
    /// Key：Drops/BabyDragon
    /// </summary>
    public sealed class Drops_BabyDragon_14ec569b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BabyDragon");


            registry.Drops.Register(table);
        }
    }
}
