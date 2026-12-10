using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰原鬼尊.txt
    /// Key：Drops/冰原鬼尊
    /// </summary>
    public sealed class Drops_冰原鬼尊_cb26ecc1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰原鬼尊");


            registry.Drops.Register(table);
        }
    }
}
