using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/神秘画轴1.txt
    /// Key：Drops/神秘画轴1
    /// </summary>
    public sealed class Drops_神秘画轴1_eba55efa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/神秘画轴1");


            registry.Drops.Register(table);
        }
    }
}
