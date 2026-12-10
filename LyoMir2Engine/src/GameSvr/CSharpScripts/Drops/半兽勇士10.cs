using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽勇士10.txt
    /// Key：Drops/半兽勇士10
    /// </summary>
    public sealed class Drops_半兽勇士10_f7665e41 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽勇士10");


            registry.Drops.Register(table);
        }
    }
}
