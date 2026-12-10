using SystemModule.Common;

namespace GameSvr
{
    public class GuildConf : IniFile
    {
        private readonly SemaphoreSlim _ioGate = new(1, 1);

        public GuildConf(string guidName, string fileName) : base(fileName)
        {
        }

        internal GuildConfigurationLoadCandidate ReadLoadCandidate(
            GuildConfigurationLoadCandidate defaults)
        {
            _ioGate.Wait();
            try
            {
                Load();
                return new GuildConfigurationLoadCandidate(
                    ReadInteger("Guild", "BuildPoint", defaults.BuildPoint),
                    ReadInteger("Guild", "Aurae", defaults.Aurae),
                    ReadInteger("Guild", "Stability", defaults.Stability),
                    ReadInteger("Guild", "Flourishing", defaults.Flourishing),
                    ReadInteger("Guild", "ChiefItemCount", defaults.ChiefItemCount),
                    ReadInt64("Guild", "Experience", defaults.Experience));
            }
            finally
            {
                _ioGate.Release();
            }
        }

        public void SaveGuildConfig(Association guild)
        {
            _ioGate.Wait();
            try
            {
                WriteString("Guild", "GuildName", guild.sGuildName);
                WriteString("Guild", "BuildPoint", guild.m_nBuildPoint);
                WriteString("Guild", "Aurae", guild.m_nAurae);
                WriteString("Guild", "Stability", guild.m_nStability);
                WriteString("Guild", "Flourishing", guild.m_nFlourishing);
                WriteString("Guild", "ChiefItemCount", guild.m_nChiefItemCount);
                WriteString("Guild", "Experience", guild.m_lExperience);
                Save();
            }
            finally
            {
                _ioGate.Release();
            }
        }

        private long ReadInt64(string section, string key, long defValue)
        {
            var raw = ReadString(section, key, string.Empty);
            return long.TryParse(raw, out var value) ? value : defValue;
        }
    }
}
