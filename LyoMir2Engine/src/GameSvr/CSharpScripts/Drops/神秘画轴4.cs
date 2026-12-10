using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/神秘画轴4.txt
    /// Key：Drops/神秘画轴4
    /// </summary>
    public sealed class Drops_神秘画轴4_70c08021 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/神秘画轴4");


            registry.Drops.Register(table);
        }
    }
}
