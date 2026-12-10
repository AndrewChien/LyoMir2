using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BlackKitten.txt
    /// Key：Drops/BlackKitten
    /// </summary>
    public sealed class Drops_BlackKitten_5250b64a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BlackKitten");


            registry.Drops.Register(table);
        }
    }
}
