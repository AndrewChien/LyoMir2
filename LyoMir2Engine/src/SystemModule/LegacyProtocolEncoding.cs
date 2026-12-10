using System.Text;

namespace SystemModule
{
    public static class LegacyProtocolEncoding
    {
        public static readonly Encoding Gb2312;
        public static readonly Encoding Gb18030;

        static LegacyProtocolEncoding()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Gb2312 = Encoding.GetEncoding("gb2312");
            Gb18030 = Encoding.GetEncoding("gb18030");
        }
    }
}
