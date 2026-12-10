using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/雷帝2.txt
    /// Key：Drops/雷帝2
    /// </summary>
    public sealed class Drops_雷帝2_433fccb5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/雷帝2");


            registry.Drops.Register(table);
        }
    }
}
