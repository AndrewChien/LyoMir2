using GameSvr.Scripting;

namespace GameSvr
{
    public partial class NormNpc
    {
        private static bool TryGetAccountProfileVariableValue(
            TPlayObject playObject,
            string variableName,
            out string value,
            out int intValue,
            out int dataType)
        {
            value = string.Empty;
            intValue = 0;
            dataType = 0;

            var field = variableName switch
            {
                SctiptDef.sVAR_ACCOUNTUSERNAME or "$177" => 1,
                SctiptDef.sVAR_ANSWER1 or "$178" => 2,
                SctiptDef.sVAR_ANSWER2 or "$179" => 3,
                SctiptDef.sVAR_BIRTHDAY or "$180" => 4,
                SctiptDef.sVAR_EMAIL or "$181" => 5,
                SctiptDef.sVAR_IDCARD or "$182" => 6,
                SctiptDef.sVAR_MOBILEPHONE or "$183" => 7,
                SctiptDef.sVAR_PASSWORD or "$184" => 8,
                SctiptDef.sVAR_QUIZ1 or "$185" => 9,
                SctiptDef.sVAR_QUIZ2 or "$186" => 10,
                _ => 0
            };
            if (field == 0)
            {
                dataType = -1;
                return false;
            }

            if (!ScriptAccountProfileService.TryLoad(playObject?.m_sUserID ?? string.Empty, out var profile))
            {
                return true;
            }

            value = field switch
            {
                1 => profile.UserName,
                2 => profile.Answer1,
                3 => profile.Answer2,
                4 => profile.BirthDay,
                5 => profile.Email,
                6 => profile.IdCard,
                7 => profile.MobilePhone,
                8 => profile.Password,
                9 => profile.Quiz1,
                10 => profile.Quiz2,
                _ => string.Empty
            };
            return true;
        }
    }
}
