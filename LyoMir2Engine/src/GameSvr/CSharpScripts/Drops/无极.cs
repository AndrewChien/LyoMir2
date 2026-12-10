using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/无极.txt
    /// Key：Drops/无极
    /// </summary>
    public sealed class Drops_无极_e51ebd70 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/无极");


            registry.Drops.Register(table);
        }
    }
}
