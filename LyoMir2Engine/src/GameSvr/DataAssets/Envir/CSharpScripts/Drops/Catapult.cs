using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Catapult.txt
    /// Key：Drops/Catapult
    /// </summary>
    public sealed class Drops_Catapult_be9ed62c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Catapult");


            registry.Drops.Register(table);
        }
    }
}
