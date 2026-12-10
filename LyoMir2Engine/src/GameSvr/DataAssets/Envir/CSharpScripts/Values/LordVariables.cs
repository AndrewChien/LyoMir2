using GameSvr.Scripting;

namespace LomScripts.Values.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Values/LordVariables.txt
    /// Key：Values/LordVariables
    /// </summary>
    public sealed class Value_LordVariables_95bd6a03 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new ValueTableDefinition("Values/LordVariables");
            table.Set("BichonLordSpawn", "Global", "2");
            table.Set("SerpentLordSpawn", "Global", "0");
            table.Set("WoomyonLordSpawn", "Global", "1");
            table.Set("MongchonLordSpawn", "Global", "0");
            table.Set("TaoVillageLordSpawn", "Global", "1");
            table.Set("PrajnaLordSpawn", "Global", "2");
            table.Set("CastleGILordSpawn", "Global", "1");
            table.Set("WastelandsLordSpawn", "Global", "0");
            table.Set("PastBichonLordSpawn", "Global", "0");
            table.Set("SeokchoLordSpawn", "Global", "0");
            table.Set("WhiteValleyLordSpawn", "Global", "1");
            table.Set("HorneyLooneyLordSpawn", "Global", "1");

            registry.Values.Register(table);
        }
    }
}
