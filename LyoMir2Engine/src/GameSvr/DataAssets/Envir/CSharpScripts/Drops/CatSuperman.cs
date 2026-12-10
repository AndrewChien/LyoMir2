using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/CatSuperman.txt
    /// Key：Drops/CatSuperman
    /// </summary>
    public sealed class Drops_CatSuperman_fd310bec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/CatSuperman");


            registry.Drops.Register(table);
        }
    }
}
