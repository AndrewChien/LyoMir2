using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/半兽战士2.txt
    /// Key：Drops/半兽战士2
    /// </summary>
    public sealed class Drops_半兽战士2_892e7a2c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/半兽战士2");


            registry.Drops.Register(table);
        }
    }
}
