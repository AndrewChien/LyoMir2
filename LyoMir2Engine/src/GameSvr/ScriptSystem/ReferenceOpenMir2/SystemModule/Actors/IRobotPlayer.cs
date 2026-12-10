using OpenMir2.Enums;
using SystemModule.Maps;

namespace SystemModule.Actors
{
    public interface IRobotPlayer : IPlayerActor
    {
        bool RobotStart { get; set; }
        bool AutoUseMagic { get; set; }
        bool DummyAutoTarget { get; set; }
        short AutoTrainMagicId { get; set; }
        int AutoTrainMagicInterval { get; set; }
        long AutoTrainMagicTick { get; set; }
        bool IsDummyHero { get; set; }
        string DummyHeroName { get; set; }
        IRobotPlayer DummyHero { get; set; }
        string ConfigFileName { get; set; }
        string ConfigListFileName { get; set; }
        string HeroConfigListFileName { get; set; }
        string FilePath { get; set; }

        void Start(FindPathType pathType);
        void Stop();
        void LoadConfig();
        bool SetAutoGoto(IEnvirnoment envir, short x, short y);
    }
}
