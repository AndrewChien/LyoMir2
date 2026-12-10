using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/食蔓草0.txt
    /// Key：Drops/食蔓草0
    /// </summary>
    public sealed class Drops_食蔓草0_4e0a03de : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/食蔓草0");


            registry.Drops.Register(table);
        }
    }
}
