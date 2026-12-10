using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火女王.txt
    /// Key：Drops/业火女王
    /// </summary>
    public sealed class Drops_业火女王_ca9b826a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火女王");


            registry.Drops.Register(table);
        }
    }
}
