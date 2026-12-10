using GameSvr.Scripting;

namespace LomScripts.Values.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Values/XMasEvent.txt
    /// Key：Values/XMasEvent
    /// </summary>
    public sealed class Value_XMasEvent_86731e0e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new ValueTableDefinition("Values/XMasEvent");
            table.Set("EvilReindeer", "Global", "4");
            table.Set("EvilReindeer0", "Global", "12");
            table.Set("Carrot", "Global", "398");
            table.Set("GlobalBuff", "Global", "2");

            registry.Values.Register(table);
        }
    }
}
