using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/LightningStone.txt
    /// Key：Drops/LightningStone
    /// </summary>
    public sealed class Drops_LightningStone_6423928c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/LightningStone");


            registry.Drops.Register(table);
        }
    }
}
