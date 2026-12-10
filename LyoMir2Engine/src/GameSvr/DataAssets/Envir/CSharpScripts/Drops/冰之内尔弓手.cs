using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰之内尔弓手.txt
    /// Key：Drops/冰之内尔弓手
    /// </summary>
    public sealed class Drops_冰之内尔弓手_1d6d9f76 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰之内尔弓手");


            registry.Drops.Register(table);
        }
    }
}
