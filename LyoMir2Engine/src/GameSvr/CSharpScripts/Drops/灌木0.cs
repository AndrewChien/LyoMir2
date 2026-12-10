using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/灌木0.txt
    /// Key：Drops/灌木0
    /// </summary>
    public sealed class Drops_灌木0_92ee44cc : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/灌木0");


            registry.Drops.Register(table);
        }
    }
}
