using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/狐月陷阱.txt
    /// Key：Drops/狐月陷阱
    /// </summary>
    public sealed class Drops_狐月陷阱_d5662015 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/狐月陷阱");


            registry.Drops.Register(table);
        }
    }
}
