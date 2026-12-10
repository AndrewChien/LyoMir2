using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/地柱.txt
    /// Key：Drops/地柱
    /// </summary>
    public sealed class Drops_地柱_1ac4c6cd : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/地柱");


            registry.Drops.Register(table);
        }
    }
}
