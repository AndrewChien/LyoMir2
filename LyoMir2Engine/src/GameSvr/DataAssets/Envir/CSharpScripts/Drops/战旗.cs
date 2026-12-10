using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/战旗.txt
    /// Key：Drops/战旗
    /// </summary>
    public sealed class Drops_战旗_905ed789 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/战旗");


            registry.Drops.Register(table);
        }
    }
}
