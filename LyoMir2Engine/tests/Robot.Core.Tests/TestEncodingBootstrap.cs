using System.Runtime.CompilerServices;
using System.Text;

namespace Robot.Core.Tests;

internal static class TestEncodingBootstrap
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }
}
