using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之冰原鬼尊.txt
    /// Key：Drops/满月之冰原鬼尊
    /// </summary>
    public sealed class Drops_满月之冰原鬼尊_ef1d0011 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之冰原鬼尊");


            registry.Drops.Register(table);
        }
    }
}
