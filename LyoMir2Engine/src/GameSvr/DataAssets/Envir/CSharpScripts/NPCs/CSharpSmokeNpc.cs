using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs
{
    [ScriptModule("npcs/csharp-smoke-npc")]
    public sealed class CSharpSmokeNpc : INpcScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var npc = registry.Npcs.For("Npc_def/CSharpSmokeNpc-0");
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("C# NPC脚本已接管该页面。");
                dialog.Button("下一页", "@next");
                dialog.Close();
                return true;
            });

            npc.Page("@next", (context, player, call, dialog) =>
            {
                dialog.Say("这是 C# NPC 的第二个页面。");
                dialog.Button("返回", "@main");
                dialog.Close();
                return true;
            });
        }
    }
}
