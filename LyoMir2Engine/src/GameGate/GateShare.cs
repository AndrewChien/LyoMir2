using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using SystemModule;
using SystemModule.Common;

namespace GameGate
{
    public class GateShare
    {
        public static bool ShowLog = true;
        /// <summary>
        /// 最大用户数
        /// </summary>
        public const int MaxSession = 5000;
        /// <summary>
        ///  网关游戏服务器之间检测超时时间
        /// </summary>
        public const long dwCheckServerTimeOutTime = 3 * 60 * 1000;
        /// <summary>
        /// 会话超时时间
        /// </summary>
        public const long dwSessionTimeOutTime = 15 * 24 * 60 * 60 * 1000;
        /// <summary>
        /// 禁止连接IP列表
        /// </summary>
        public static StringList BlockIPList = null;
        /// <summary>
        /// 临时禁止连接IP列表
        /// </summary>
        public static IList<string> TempBlockIPList = null;
        /// <summary>
        /// 聊天过滤命令列表
        /// </summary>
        public static ConcurrentDictionary<string, byte> ChatCommandFilter;
        public static Dictionary<string, ClientSession> PunishList;
        public static HardwareFilter HWFilter;

        public static void Initialization()
        {
            BlockIPList = new StringList();
            TempBlockIPList = new List<string>();
            PunishList = new Dictionary<string, ClientSession>();
            ChatCommandFilter = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public class HardwareHeader : Packets
    {
        public uint dwMagicCode;
        public byte[] xMd5Digest;

        public HardwareHeader()
        {
            xMd5Digest = new byte[16];
        }

        public HardwareHeader(byte[] buffer) : base(buffer)
        {

        }

        protected override void ReadPacket(BinaryReader reader)
        {
            dwMagicCode = reader.ReadUInt32();
            xMd5Digest = reader.ReadBytes(16);
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(dwMagicCode);
            var digest = new byte[16];
            if (xMd5Digest != null)
            {
                Buffer.BlockCopy(xMd5Digest, 0, digest, 0, Math.Min(xMd5Digest.Length, digest.Length));
            }

            writer.Write(digest);
        }
    }
}
