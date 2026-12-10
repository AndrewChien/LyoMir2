using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/AngryBird.txt
    /// Key：Drops/AngryBird
    /// </summary>
    public sealed class Drops_AngryBird_94aa1148 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/AngryBird");


            registry.Drops.Register(table);
        }
    }
}
