using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰原怪兽.txt
    /// Key：Drops/冰原怪兽
    /// </summary>
    public sealed class Drops_冰原怪兽_381d63c9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰原怪兽");


            registry.Drops.Register(table);
        }
    }
}
