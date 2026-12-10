using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/熊.txt
    /// Key：Drops/熊
    /// </summary>
    public sealed class Drops_熊_41958c18 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/熊");


            registry.Drops.Register(table);
        }
    }
}
