using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/焱门客.txt
    /// Key：Drops/焱门客
    /// </summary>
    public sealed class Drops_焱门客_8d46b64d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/焱门客");


            registry.Drops.Register(table);
        }
    }
}
