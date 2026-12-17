using System.Runtime.InteropServices;

namespace Assistant
{
    internal class DLLImport
    {
        internal class ZLib_macos
        {
            // Mono resolves "libz" against the system zlib (dyld shared cache).
            private const string ZLibLibrary = "libz";

            [DllImport(ZLibLibrary)]
            internal static extern string zlibVersion();

            [DllImport(ZLibLibrary)]
            internal static extern ZLibError compress(byte[] dest, ref int destLength, byte[] source, int sourceLength);

            [DllImport(ZLibLibrary)]
            internal static extern ZLibError compress2(byte[] dest, ref int destLength, byte[] source, int sourceLength, ZLibCompressionLevel level);

            [DllImport(ZLibLibrary)]
            internal static extern ZLibError uncompress(byte[] dest, ref int destLen, byte[] source, int sourceLen);
        }

        internal static class ZLibNative
        {
            internal static string zlibVersion()
            {
                return ZLib_macos.zlibVersion();
            }

            internal static ZLibError compress(byte[] dest, ref int destLength, byte[] source, int sourceLength)
            {
                return ZLib_macos.compress(dest, ref destLength, source, sourceLength);
            }

            internal static ZLibError compress2(byte[] dest, ref int destLength, byte[] source, int sourceLength, ZLibCompressionLevel level)
            {
                return ZLib_macos.compress2(dest, ref destLength, source, sourceLength, level);
            }

            internal static ZLibError uncompress(byte[] dest, ref int destLen, byte[] source, int sourceLen)
            {
                return ZLib_macos.uncompress(dest, ref destLen, source, sourceLen);
            }
        }
    }
}
