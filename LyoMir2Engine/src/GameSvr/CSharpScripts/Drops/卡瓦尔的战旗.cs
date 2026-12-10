using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卡瓦尔的战旗.txt
    /// Key：Drops/卡瓦尔的战旗
    /// </summary>
    public sealed class Drops_卡瓦尔的战旗_6375c0f0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卡瓦尔的战旗");


            registry.Drops.Register(table);
        }
    }
}
