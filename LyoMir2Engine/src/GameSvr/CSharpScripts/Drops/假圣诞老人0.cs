using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/假圣诞老人0.txt
    /// Key：Drops/假圣诞老人0
    /// </summary>
    public sealed class Drops_假圣诞老人0_6ab01e4e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/假圣诞老人0");


            registry.Drops.Register(table);
        }
    }
}
