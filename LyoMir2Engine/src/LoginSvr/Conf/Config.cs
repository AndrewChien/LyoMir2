using System.Collections.Generic;

using SystemModule.Common;

namespace LoginSvr
{
    public class Config
    {
        public string sDBServer;
        public int nDBSPort;
        public string sFeeServer;
        public int nFeePort;
        public string sLogServer;
        public int nLogPort;
        public string sGateAddr;
        public int nGatePort;
        public string sServerAddr;
        public int nServerPort;
        public string sMonAddr;
        public int nMonPort;
        public string sGateIPaddr;
        public string sFeedIDList;
        public string sFeedIPList;
        public bool TestServer;
        /// <summary>
        /// 是否允许创建账号
        /// </summary>
        public bool boEnableMakingID;
        public bool boDynamicIPMode;
        public int nReadyServers;
        public IList<TConnInfo> SessionList;
        public IList<string> ServerNameList;
        public Dictionary<string, int> AccountCostList;
        public Dictionary<string, int> IPaddrCostList;
        public bool ShowDetailMsg;
        public int nRouteCount;
        public TGateRoute[] GateRoute;
        public string ConnctionString;
        public string SqliteConnctionString;
        public string DbType;
        public MySqlConnectionOptions MySqlConnectionOptions;

        public Config()
        {
            sDBServer = "127.0.0.1";
            nDBSPort = 16300;
            sFeeServer = "127.0.0.1";
            nFeePort = 16301;
            sLogServer = "127.0.0.1";
            nLogPort = 16301;
            sGateAddr = "*";
            nGatePort = 5500;
            sServerAddr = "*";
            nServerPort = 5600;
            sMonAddr = "*";
            nMonPort = 3000;
            sFeedIDList = "FeedIDList.txt";
            sFeedIPList = "FeedIPList.txt";
            TestServer = true;
            boEnableMakingID = true;
            boDynamicIPMode = false;
            nReadyServers = 0;
            ShowDetailMsg = false;
            GateRoute = new TGateRoute[60];
            ConnctionString = DatabaseConfig.DefaultMySqlConnectionString;
            SqliteConnctionString = DatabaseConfig.DefaultSqliteConnectionString;
            DbType = DatabaseConfig.DefaultProviderName;
            MySqlConnectionOptions = DatabaseConfig.CreateDefaultMySqlConnectionOptions();
        }
    }

}
