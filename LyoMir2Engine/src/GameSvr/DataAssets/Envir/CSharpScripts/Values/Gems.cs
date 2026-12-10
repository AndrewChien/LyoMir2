using GameSvr.Scripting;

namespace LomScripts.Values.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Values/Gems.txt
    /// Key：Values/Gems
    /// </summary>
    public sealed class Value_Gems_63bebf8a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new ValueTableDefinition("Values/Gems");
            table.Set("Durability", "Global", "4");
            table.Set("Protection", "Global", "3");
            table.Set("EvilSlayer", "Global", "2");
            table.Set("Bravery", "Global", "0");
            table.Set("Magic", "Global", "0");
            table.Set("Soul", "Global", "0");
            table.Set("Poison", "Global", "0");
            table.Set("Freezing", "Global", "0");
            table.Set("Agility", "Global", "0");
            table.Set("Accuracy", "Global", "0");
            table.Set("Storm", "Global", "0");
            table.Set("Disillusion", "Global", "0");
            table.Set("Endurance", "Global", "0");

            registry.Values.Register(table);
        }
    }
}
