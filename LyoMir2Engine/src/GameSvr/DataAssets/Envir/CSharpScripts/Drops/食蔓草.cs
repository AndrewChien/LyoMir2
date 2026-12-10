using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/食蔓草.txt
    /// Key：Drops/食蔓草
    /// </summary>
    public sealed class Drops_食蔓草_c4b4ac06 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/食蔓草");


            registry.Drops.Register(table);
        }
    }
}
