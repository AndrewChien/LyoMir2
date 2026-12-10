using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异多头奥玛.txt
    /// Key：Drops/变异多头奥玛
    /// </summary>
    public sealed class Drops_变异多头奥玛_cb32bce4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异多头奥玛");


            registry.Drops.Register(table);
        }
    }
}
