using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/神秘画轴3.txt
    /// Key：Drops/神秘画轴3
    /// </summary>
    public sealed class Drops_神秘画轴3_dd1afbaf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/神秘画轴3");


            registry.Drops.Register(table);
        }
    }
}
