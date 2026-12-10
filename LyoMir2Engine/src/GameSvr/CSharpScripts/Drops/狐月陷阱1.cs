using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月陷阱1.txt
    /// Key：Drops/狐月陷阱1
    /// </summary>
    public sealed class Drops_狐月陷阱1_63620e04 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月陷阱1");


            registry.Drops.Register(table);
        }
    }
}
