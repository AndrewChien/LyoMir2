using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/土巨人.txt
    /// Key：Drops/土巨人
    /// </summary>
    public sealed class Drops_土巨人_c9d4b968 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/土巨人");


            registry.Drops.Register(table);
        }
    }
}
