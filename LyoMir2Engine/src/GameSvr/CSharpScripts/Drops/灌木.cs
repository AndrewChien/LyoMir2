using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/灌木.txt
    /// Key：Drops/灌木
    /// </summary>
    public sealed class Drops_灌木_c02e59cd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/灌木");


            registry.Drops.Register(table);
        }
    }
}
