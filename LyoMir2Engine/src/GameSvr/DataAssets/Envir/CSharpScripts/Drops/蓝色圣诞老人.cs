using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蓝色圣诞老人.txt
    /// Key：Drops/蓝色圣诞老人
    /// </summary>
    public sealed class Drops_蓝色圣诞老人_3d3b65e5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蓝色圣诞老人");


            registry.Drops.Register(table);
        }
    }
}
