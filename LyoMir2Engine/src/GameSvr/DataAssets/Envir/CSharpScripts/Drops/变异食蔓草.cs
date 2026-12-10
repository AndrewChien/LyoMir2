using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异食蔓草.txt
    /// Key：Drops/变异食蔓草
    /// </summary>
    public sealed class Drops_变异食蔓草_7f093693 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异食蔓草");


            registry.Drops.Register(table);
        }
    }
}
