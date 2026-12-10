using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/祖玛火魔弓.txt
    /// Key：Drops/祖玛火魔弓
    /// </summary>
    public sealed class Drops_祖玛火魔弓_ffdf98e4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/祖玛火魔弓");


            registry.Drops.Register(table);
        }
    }
}
