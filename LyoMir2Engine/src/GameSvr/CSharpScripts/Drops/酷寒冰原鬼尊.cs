using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/酷寒冰原鬼尊.txt
    /// Key：Drops/酷寒冰原鬼尊
    /// </summary>
    public sealed class Drops_酷寒冰原鬼尊_cae1c6dc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/酷寒冰原鬼尊");


            registry.Drops.Register(table);
        }
    }
}
