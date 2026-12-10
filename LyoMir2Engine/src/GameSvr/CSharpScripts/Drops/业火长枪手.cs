using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火长枪手.txt
    /// Key：Drops/业火长枪手
    /// </summary>
    public sealed class Drops_业火长枪手_def1ae60 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火长枪手");


            registry.Drops.Register(table);
        }
    }
}
