using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰原怪兽0.txt
    /// Key：Drops/冰原怪兽0
    /// </summary>
    public sealed class Drops_冰原怪兽0_2921593e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰原怪兽0");


            registry.Drops.Register(table);
        }
    }
}
