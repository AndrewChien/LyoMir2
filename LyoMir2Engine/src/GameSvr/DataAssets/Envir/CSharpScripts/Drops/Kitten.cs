using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Kitten.txt
    /// Key：Drops/Kitten
    /// </summary>
    public sealed class Drops_Kitten_284958a3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Kitten");


            registry.Drops.Register(table);
        }
    }
}
