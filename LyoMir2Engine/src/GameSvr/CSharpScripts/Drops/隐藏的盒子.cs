using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/隐藏的盒子.txt
    /// Key：Drops/隐藏的盒子
    /// </summary>
    public sealed class Drops_隐藏的盒子_10176220 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/隐藏的盒子");

            table.Drops.Add(DropEntryDefinition.GoldDrop(10, 500u));
            table.Drops.Add(DropEntryDefinition.Item(1, "失窃的金币", questRequired: true));

            registry.Drops.Register(table);
        }
    }
}
