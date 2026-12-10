namespace MirClient.Core.Systems;

public enum LegacyLoginChangePasswordField
{
    Account = 0,
    CurrentPassword = 1,
    NewPassword = 2,
    RepeatPassword = 3
}

public enum LegacyLoginAccountDialogField
{
    Account = 0,
    Password = 1,
    ConfirmPassword = 2,
    UserName = 3,
    SSNo = 4,
    BirthDay = 5,
    Quiz1 = 6,
    Answer1 = 7,
    Quiz2 = 8,
    Answer2 = 9,
    Phone = 10,
    MobilePhone = 11,
    EMail = 12
}

public readonly record struct LegacyLoginEditSpec(
    int Index,
    int Left,
    int Top,
    int Width,
    int Height,
    int MaxGbkBytes,
    bool Password,
    bool Visible);

public static class LegacyLoginAccountDialogRules
{
    public const int ChangePasswordFieldCount = 4;
    public const int NewAccountFieldCount = 13;
    public const int EditHeight = 16;

    private static readonly LegacyLoginEditSpec[] ChangePasswordFieldSpecs =
    [
        new((int)LegacyLoginChangePasswordField.Account, 239, 117, 137, EditHeight, 10, Password: false, Visible: true),
        new((int)LegacyLoginChangePasswordField.CurrentPassword, 239, 149, 137, EditHeight, 10, Password: true, Visible: true),
        new((int)LegacyLoginChangePasswordField.NewPassword, 239, 176, 137, EditHeight, 10, Password: true, Visible: true),
        new((int)LegacyLoginChangePasswordField.RepeatPassword, 239, 208, 137, EditHeight, 10, Password: true, Visible: true)
    ];

    private static readonly LegacyLoginEditSpec[] NewAccountFieldSpecs =
    [
        new((int)LegacyLoginAccountDialogField.Account, 161, 116, 116, EditHeight, 10, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.Password, 161, 137, 116, EditHeight, 10, Password: true, Visible: true),
        new((int)LegacyLoginAccountDialogField.ConfirmPassword, 161, 158, 116, EditHeight, 10, Password: true, Visible: true),
        new((int)LegacyLoginAccountDialogField.UserName, 161, 187, 116, EditHeight, 20, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.SSNo, 161, 207, 116, EditHeight, 14, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.BirthDay, 161, 227, 116, EditHeight, 10, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.Quiz1, 161, 256, 163, EditHeight, 20, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.Answer1, 161, 276, 163, EditHeight, 12, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.Quiz2, 161, 297, 163, EditHeight, 20, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.Answer2, 161, 317, 163, EditHeight, 12, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.Phone, 161, 347, 116, EditHeight, 14, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.MobilePhone, 161, 368, 116, EditHeight, 13, Password: false, Visible: true),
        new((int)LegacyLoginAccountDialogField.EMail, 161, 388, 116, EditHeight, 40, Password: false, Visible: true)
    ];

    private static readonly LegacyLoginEditSpec[] EnglishVersionNewAccountFieldSpecs =
    [
        NewAccountFieldSpecs[0],
        NewAccountFieldSpecs[1],
        NewAccountFieldSpecs[2],
        NewAccountFieldSpecs[3],
        NewAccountFieldSpecs[4] with { Visible = false },
        NewAccountFieldSpecs[5],
        NewAccountFieldSpecs[6],
        NewAccountFieldSpecs[7],
        NewAccountFieldSpecs[8],
        NewAccountFieldSpecs[9],
        NewAccountFieldSpecs[10],
        NewAccountFieldSpecs[11],
        NewAccountFieldSpecs[12]
    ];

    public static IReadOnlyList<LegacyLoginEditSpec> GetChangePasswordFieldSpecs() => ChangePasswordFieldSpecs;

    public static IReadOnlyList<LegacyLoginEditSpec> GetNewAccountFieldSpecs(bool englishVersion) =>
        englishVersion ? EnglishVersionNewAccountFieldSpecs : NewAccountFieldSpecs;

    public static bool TryGetChangePasswordFieldSpec(int index, out LegacyLoginEditSpec spec)
    {
        if ((uint)index >= ChangePasswordFieldSpecs.Length)
        {
            spec = default;
            return false;
        }

        spec = ChangePasswordFieldSpecs[index];
        return true;
    }

    public static bool TryGetNewAccountFieldSpec(int index, bool englishVersion, out LegacyLoginEditSpec spec)
    {
        IReadOnlyList<LegacyLoginEditSpec> specs = GetNewAccountFieldSpecs(englishVersion);
        if ((uint)index >= specs.Count)
        {
            spec = default;
            return false;
        }

        spec = specs[index];
        return true;
    }

    public static int GetNextChangePasswordFieldIndex(int currentIndex, bool backward = false) =>
        WrapIndex(currentIndex + (backward ? -1 : 1), ChangePasswordFieldSpecs.Length);

    public static int GetNextNewAccountFieldIndex(int currentIndex, bool englishVersion, bool backward = false)
    {
        IReadOnlyList<LegacyLoginEditSpec> specs = GetNewAccountFieldSpecs(englishVersion);
        int next = WrapIndex(currentIndex + (backward ? -1 : 1), specs.Count);
        while (!specs[next].Visible)
            next = WrapIndex(next + (backward ? -1 : 1), specs.Count);
        return next;
    }

    public static bool IsNewAccountFieldVisible(int index, bool englishVersion) =>
        TryGetNewAccountFieldSpec(index, englishVersion, out LegacyLoginEditSpec spec) && spec.Visible;

    private static int WrapIndex(int index, int count)
    {
        if (count <= 0)
            return -1;

        int wrapped = index % count;
        return wrapped < 0 ? wrapped + count : wrapped;
    }
}
