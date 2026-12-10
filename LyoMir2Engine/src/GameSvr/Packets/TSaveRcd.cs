using SystemModule;

namespace GameSvr
{
    public class TSaveRcd
    {
        public string sAccount;
        public string sChrName;
        public int nSessionID;
        public TPlayObject PlayObject;
        public THumDataInfo HumanRcd;
        public int nReTryCount;
        public int CaptureThreadId;
        public DateTime CapturedAtUtc;
        public string JournalId;
        public string JournalFilePath;
        public long PersistenceBarrierEpoch;

        public TSaveRcd()
        {
            HumanRcd = new THumDataInfo();
        }
    }
}
