using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/阿卡沙.txt
    /// Key：Drops/阿卡沙
    /// </summary>
    public sealed class Drops_阿卡沙_b4ee83ca : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/阿卡沙");


            registry.Drops.Register(table);
        }
    }
}
