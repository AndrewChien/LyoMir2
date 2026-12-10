using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蓝色圣诞老人0.txt
    /// Key：Drops/蓝色圣诞老人0
    /// </summary>
    public sealed class Drops_蓝色圣诞老人0_bc376886 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蓝色圣诞老人0");


            registry.Drops.Register(table);
        }
    }
}
