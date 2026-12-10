using GameSvr.Scripting;

namespace LomScripts.Events
{
    /// <summary>
    /// 对齐 Envir/Events 下的旧事件文件；不再注册 TextFileDefinition。
    /// </summary>
    public sealed class LegacyEventDefinitions : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterNoop(registry, "Events/gumi203-Event-42");
            RegisterNoop(registry, "Events/gumi203-Event-43");
            RegisterNoop(registry, "Events/gumi203-Event-44");
            RegisterNoop(registry, "Events/gumi2031-Event-49");
            RegisterNoop(registry, "Events/gumi2031-Event-50");
            RegisterNoop(registry, "Events/gumi2031-Event-51");
            RegisterNoop(registry, "Events/gumi2031-Event-52");
            RegisterNoop(registry, "Events/gumi204-Event-45");
            RegisterNoop(registry, "Events/gumi204-Event-46");
            RegisterNoop(registry, "Events/gumi204-Event-47");
            RegisterNoop(registry, "Events/gumi204-Event-48");
            RegisterNoop(registry, "Events/gumi2041-Event-53");
            RegisterNoop(registry, "Events/gumi2041-Event-54");
            RegisterNoop(registry, "Events/gumi2041-Event-55");
            RegisterNoop(registry, "Events/gumi2041-Event-56");

            registry.RegisterEvent(new ScriptEventDefinition("Events/0-Event-40")
                .AsCriticalSynchronous()
                .On("@_EventReward", (context, player, eventKey, label) =>
                {
                    GiveCityLordReward(context, player);
                    context.Api.Hint(player, "您已完成比奇城主交付的任务");
                    return ScriptHookResult.Handled;
                }));

            registry.RegisterEvent(new ScriptEventDefinition("Events/gumi203-Event-41")
                .AsCriticalSynchronous()
                .On("@_EventReward", (context, player, eventKey, label) =>
                {
                    GiveCityLordReward(context, player);
                    GiveFortuneItems(context, player);
                    context.Api.Hint(player, "我看见你的比奇石雕像！");
                    return ScriptHookResult.Handled;
                }));

            registry.RegisterEvent(new ScriptEventDefinition("Events/Event/Event41")
                .AsCriticalSynchronous()
                .On("@Main", (context, player, eventKey, label) =>
                {
                    GiveFortuneItems(context, player);
                    return ScriptHookResult.Handled;
                }));
        }

        private static void RegisterNoop(ScriptRegistry registry, string key)
        {
            registry.RegisterEvent(new ScriptEventDefinition(key).AsCriticalSynchronous());
        }

        private static void GiveCityLordReward(ScriptContext context, TPlayObject player)
        {
            context.Api.GiveExp(player, 12000);
            context.Api.GiveGold(player, 120000);
            context.Api.AddAttributePoint(player, 2);
        }

        private static void GiveFortuneItems(ScriptContext context, TPlayObject player)
        {
            context.Api.GiveItem(player, "FortuneWeapon");
            context.Api.GiveItem(player, "FortuneArmour");
            context.Api.GiveItem(player, "FortuneAccessory");
            context.Api.GiveItem(player, "FortuneOrb");
        }
    }
}
