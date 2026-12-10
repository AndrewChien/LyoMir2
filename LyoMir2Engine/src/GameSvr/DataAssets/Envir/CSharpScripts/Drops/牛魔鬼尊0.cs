using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/牛魔鬼尊0.txt
    /// Key：Drops/牛魔鬼尊0
    /// </summary>
    public sealed class Drops_牛魔鬼尊0_12ffad69 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/牛魔鬼尊0");


            registry.Drops.Register(table);
        }
    }
}
