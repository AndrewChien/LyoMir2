using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之镰神将.txt
    /// Key：Drops/月之镰神将
    /// </summary>
    public sealed class Drops_月之镰神将_e9feaa73 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之镰神将");


            registry.Drops.Register(table);
        }
    }
}
