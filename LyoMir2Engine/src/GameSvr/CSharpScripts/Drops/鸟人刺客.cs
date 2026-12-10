using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/鸟人刺客.txt
    /// Key：Drops/鸟人刺客
    /// </summary>
    public sealed class Drops_鸟人刺客_724a4a9c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/鸟人刺客");


            registry.Drops.Register(table);
        }
    }
}
