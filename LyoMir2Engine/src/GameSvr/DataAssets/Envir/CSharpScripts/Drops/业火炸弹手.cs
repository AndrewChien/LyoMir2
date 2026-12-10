using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火炸弹手.txt
    /// Key：Drops/业火炸弹手
    /// </summary>
    public sealed class Drops_业火炸弹手_994ab2ee : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火炸弹手");


            registry.Drops.Register(table);
        }
    }
}
