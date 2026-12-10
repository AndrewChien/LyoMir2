using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/假圣诞老人.txt
    /// Key：Drops/假圣诞老人
    /// </summary>
    public sealed class Drops_假圣诞老人_2bf4a793 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/假圣诞老人");


            registry.Drops.Register(table);
        }
    }
}
