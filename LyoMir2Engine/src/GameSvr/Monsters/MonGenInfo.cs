namespace GameSvr
{
    public class MonGenInfo
    {
        public MonGenInfo()
        {
            CertList = new LegacySpatialOrderList<TBaseObject>(LegacySpatialOrder.SetCertificate);
        }

        public string sMapName;
        public int nX;
        public int nY;
        public string sMonName;
        public int nRange;
        public int nCount;
        public int nActiveCount;
        public int dwZenTime;
        public int nMissionGenRate;
        public string sScriptTriggerLabel;
        public IList<TBaseObject> CertList;
        public int CertCount;
        public object Envir;
        public int nRace;
        public int dwStartTick;
        internal int SpatialLegacyOrder = -1;
    }
}
