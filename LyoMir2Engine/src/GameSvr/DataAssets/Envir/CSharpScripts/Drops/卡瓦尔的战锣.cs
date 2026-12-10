using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卡瓦尔的战锣.txt
    /// Key：Drops/卡瓦尔的战锣
    /// </summary>
    public sealed class Drops_卡瓦尔的战锣_fc6ba966 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卡瓦尔的战锣");


            registry.Drops.Register(table);
        }
    }
}
