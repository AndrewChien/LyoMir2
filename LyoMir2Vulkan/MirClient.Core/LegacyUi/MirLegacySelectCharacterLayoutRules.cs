namespace MirClient.Core.LegacyUi;

public enum MirLegacySelectCharacterTextLine
{
    Name = 0,
    Level = 1,
    Job = 2
}

public static class MirLegacySelectCharacterLayoutRules
{
    public static void GetCharacterSlotPositions(
        byte job,
        byte sex,
        int slotIndex,
        int baseX,
        int baseY,
        out int bx,
        out int by,
        out int fx,
        out int fy,
        out int ex,
        out int ey)
    {
        ex = baseX + 90;
        ey = baseY + 58;

        bx = baseX + 71;
        by = baseY + 52;
        fx = bx;
        fy = by;

        switch (job)
        {
            case 0:
            {
                if (sex == 0)
                {
                    bx = baseX + 71;
                    by = baseY + 52;
                    fx = bx;
                    fy = by;
                }
                else
                {
                    bx = baseX + 65;
                    by = baseY + 55;
                    fx = bx;
                    fy = by;
                }

                break;
            }
            case 1:
            {
                if (sex == 0)
                {
                    bx = baseX + 77;
                    by = baseY + 46;
                    fx = bx;
                    fy = by;
                }
                else
                {
                    bx = baseX + 171;
                    by = baseY + 97;
                    fx = bx - 30;
                    fy = by - 14;
                }

                break;
            }
            case 2:
            {
                if (sex == 0)
                {
                    bx = baseX + 85;
                    by = baseY + 63;
                    fx = bx;
                    fy = by;
                }
                else
                {
                    bx = baseX + 164;
                    by = baseY + 103;
                    fx = bx - 23;
                    fy = by - 20;
                }

                break;
            }
        }

        if (slotIndex == 1)
        {
            ex = baseX + 430;
            ey = baseY + 60;
            bx += 340;
            by += 2;
            fx += 340;
            fy += 2;
        }
    }

    public static (int X, int Y) GetCharacterTextPosition(int slotIndex, int baseX, int baseY, MirLegacySelectCharacterTextLine line)
    {
        return slotIndex switch
        {
            0 => line switch
            {
                MirLegacySelectCharacterTextLine.Name => (baseX + 117, baseY + 494 + 2),
                MirLegacySelectCharacterTextLine.Level => (baseX + 117, baseY + 523),
                MirLegacySelectCharacterTextLine.Job => (baseX + 117, baseY + 553),
                _ => (baseX + 117, baseY + 494 + 2)
            },
            1 => line switch
            {
                MirLegacySelectCharacterTextLine.Name => (baseX + 671, baseY + 496 + 4),
                MirLegacySelectCharacterTextLine.Level => (baseX + 671, baseY + 525),
                MirLegacySelectCharacterTextLine.Job => (baseX + 671, baseY + 555),
                _ => (baseX + 671, baseY + 496 + 4)
            },
            _ => (baseX + 117, baseY + 494 + 2)
        };
    }

    public static (int X, int Y) GetCreateCharacterDialogPosition(int slotIndex, int baseX, int baseY)
    {
        int left = slotIndex == 0 ? baseX + 415 : baseX + 75;
        return (left, baseY + 15);
    }

    public static (int X, int Y) GetRestoreDeletedDialogPosition(int baseX, int baseY)
    {
        return (baseX + 120, baseY + 88);
    }

    public static (int X, int Y, int W, int H) GetRestoreDeletedListBounds(int count)
    {
        int width = MirLegacySelectCharacterRules.DeletedCharacterListRight - MirLegacySelectCharacterRules.DeletedCharacterListLeft;
        int height = MirLegacySelectCharacterRules.DeletedCharacterListLineHeight * MirLegacySelectCharacterRules.GetDeletedCharacterVisibleRowCount(count);
        return (MirLegacySelectCharacterRules.DeletedCharacterListLeft, MirLegacySelectCharacterRules.DeletedCharacterListTop, width, height);
    }
}
