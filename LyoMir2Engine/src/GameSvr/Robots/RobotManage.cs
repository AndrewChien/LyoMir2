using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class RobotManage
    {
        private IList<RobotObject> _robotHumanList = null;
        private volatile bool _enabled = true;

        public RobotManage()
        {
            _robotHumanList = new List<RobotObject>();
            LoadRobot();
        }

        ~RobotManage()
        {
            UnLoadRobot();
            _robotHumanList = null;
        }

        private void LoadRobot()
        {
            var sRobotName = string.Empty;
            var sScriptFileName = string.Empty;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Robot.txt");
            if (!File.Exists(sFileName)) return;
            using var LoadList = new StringList();
            LoadList.LoadFromFile(sFileName);
            for (var i = 0; i < LoadList.Count; i++)
            {
                var sLineText = LoadList[i];
                if (sLineText == "" || sLineText[0] == ';') continue;
                sLineText = HUtil32.GetValidStr3(sLineText, ref sRobotName, new string[] { " ", "/", "\t" });
                sLineText = HUtil32.GetValidStr3(sLineText, ref sScriptFileName, new string[] { " ", "/", "\t" });
                if (sRobotName == "" || sScriptFileName == "") continue;
                var RobotHuman = new RobotObject();
                RobotHuman.m_sCharName = sRobotName;
                RobotHuman.m_sScriptFileName = sScriptFileName;
                RobotHuman.LoadScript();
                _robotHumanList.Add(RobotHuman);
            }
        }

        public void ReLoadRobot()
        {
            UnLoadRobot();
            LoadRobot();
        }

        public void Start()
        {
            _enabled = true;
        }

        public void Stop()
        {
            _enabled = false;
        }

        public void Run()
        {
            if (!_enabled)
            {
                return;
            }

            try
            {
                for (var i = _robotHumanList.Count - 1; i >= 0; i--)
                {
                    _robotHumanList[i].Run();
                }
            }
            catch (Exception e)
            {
                M2Share.LogException(
                    "Scripts",
                    "RobotManage.RunFailed",
                    e,
                    "旧机器人定时脚本执行失败。");
            }
        }

        private void UnLoadRobot()
        {
            for (var i = 0; i < _robotHumanList.Count; i++)
            {
                _robotHumanList[i] = null;
            }
            _robotHumanList.Clear();
        }
    }
}
