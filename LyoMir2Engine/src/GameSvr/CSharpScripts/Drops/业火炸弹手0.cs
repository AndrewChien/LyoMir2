using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火炸弹手0.txt
    /// Key：Drops/业火炸弹手0
    /// </summary>
    public sealed class Drops_业火炸弹手0_e6d0643c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火炸弹手0");


            registry.Drops.Register(table);
        }
    }
}
