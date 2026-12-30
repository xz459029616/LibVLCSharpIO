using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LibVLCSharpLg.common
{
    /// <summary>
    /// 本地测试视频生成器：生成无需网络即可播放的标准 AVI（RGB24）测试流文件，
    /// 供设置界面和自测使用，避免依赖现场 RTSP 服务器。
    /// </summary>
    public static class TestMediaGenerator
    {
        public const int FileCount = 4;
        private const int Width = 160;
        private const int Height = 96;
        private const int FrameCount = 20;
        private const int Fps = 10;

        private static readonly byte[][] Palette =
        {
            new byte[] { 220, 60, 60 },
            new byte[] { 60, 190, 90 },
            new byte[] { 60, 130, 230 },
            new byte[] { 230, 180, 50 }
        };

        public static string ResolveDirectory()
        {
            var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestMedia");
            try
            {
                Directory.CreateDirectory(dir);
                var probe = Path.Combine(dir, ".probe");
                File.WriteAllText(probe, string.Empty);
                File.Delete(probe);
                return dir;
            }
            catch (Exception)
            {
                dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "LibVLCSharpIOT", "TestMedia");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        /// <summary>
        /// 确保本地测试视频存在，并返回可用于 LibVLC 播放的 file:/// 地址列表
        /// </summary>
        public static List<string> EnsureTestUrls()
        {
            var dir = ResolveDirectory();
            var urls = new List<string>();
            for (int i = 0; i < FileCount; i++)
            {
                var path = Path.Combine(dir, string.Format("test_video_{0}.avi", i + 1));
                if (!File.Exists(path) || new FileInfo(path).Length < 1024)
                {
                    WriteAvi(path, Palette[i]);
                }
                urls.Add(new Uri(path).AbsoluteUri);
            }
            return urls;
        }

        /// <summary>
        /// 生成带移动色块与序号信息的 AVI 文件（RIFF/AVI 1.0 标准结构）
        /// </summary>
        public static void WriteAvi(string path, byte[] color)
        {
            var frameSize = Width * Height * 3;
            var frames = new byte[FrameCount][];
            for (int f = 0; f < FrameCount; f++)
            {
                var frame = new byte[frameSize];
                var barX = (f * 11) % Width;
                var barWidth = 24;
                for (int y = 0; y < Height; y++)
                {
                    int row = (Height - 1 - y) * Width * 3; // BMP 自底向上
                    for (int x = 0; x < Width; x++)
                    {
                        int idx = row + x * 3;
                        bool inBar = x >= barX && x < barX + barWidth;
                        bool inStripe = (y / 12) % 2 == 0;
                        byte r = inBar ? (byte)245 : (inStripe ? color[0] : (byte)(color[0] / 3));
                        byte g = inBar ? (byte)245 : (inStripe ? color[1] : (byte)(color[1] / 3));
                        byte b = inBar ? (byte)245 : (inStripe ? color[2] : (byte)(color[2] / 3));
                        frame[idx] = b;
                        frame[idx + 1] = g;
                        frame[idx + 2] = r;
                    }
                }
                frames[f] = frame;
            }

            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs, Encoding.ASCII))
            {
                var moviPayloadSize = 4 + FrameCount * (8 + frameSize + (frameSize % 2));
                var strlChunkSize = 8 + 4 + (8 + 56) + (8 + 40); // LIST strl 整块（含 8 字节块头）
                var hdrlPayloadSize = 4 + (8 + 56) + strlChunkSize;
                var riffSize = 4 + (8 + hdrlPayloadSize) + (8 + moviPayloadSize) + (8 + FrameCount * 16);

                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(riffSize);
                bw.Write(Encoding.ASCII.GetBytes("AVI "));

                // LIST hdrl
                bw.Write(Encoding.ASCII.GetBytes("LIST"));
                bw.Write(hdrlPayloadSize);
                bw.Write(Encoding.ASCII.GetBytes("hdrl"));

                // avih (56 bytes)
                bw.Write(Encoding.ASCII.GetBytes("avih"));
                bw.Write(56);
                bw.Write(1000000 / Fps);          // dwMicroSecPerFrame
                bw.Write(frameSize * Fps);        // dwMaxBytesPerSec
                bw.Write(0);                      // dwPaddingGranularity
                bw.Write(0x10);                   // AVIF_HASINDEX
                bw.Write(FrameCount);             // dwTotalFrames
                bw.Write(0);                      // dwInitialFrames
                bw.Write(1);                      // dwStreams
                bw.Write(frameSize);              // dwSuggestedBufferSize
                bw.Write(Width);
                bw.Write(Height);
                for (int i = 0; i < 4; i++) bw.Write(0);

                // LIST strl
                bw.Write(Encoding.ASCII.GetBytes("LIST"));
                bw.Write(4 + (8 + 56) + (8 + 40));
                bw.Write(Encoding.ASCII.GetBytes("strl"));

                // strh (56 bytes)
                bw.Write(Encoding.ASCII.GetBytes("strh"));
                bw.Write(56);
                bw.Write(Encoding.ASCII.GetBytes("vids"));
                bw.Write(Encoding.ASCII.GetBytes("DIB "));
                bw.Write(0);                      // dwFlags
                bw.Write((short)0);               // wPriority
                bw.Write((short)0);               // wLanguage
                bw.Write(0);                      // dwInitialFrames
                bw.Write(1);                      // dwScale
                bw.Write(Fps);                    // dwRate
                bw.Write(0);                      // dwStart
                bw.Write(FrameCount);             // dwLength
                bw.Write(frameSize);              // dwSuggestedBufferSize
                bw.Write(-1);                     // dwQuality
                bw.Write(0);                      // dwSampleSize
                bw.Write((short)0);               // rcFrame.left
                bw.Write((short)0);               // rcFrame.top
                bw.Write((short)Width);           // rcFrame.right
                bw.Write((short)Height);          // rcFrame.bottom

                // strf BITMAPINFOHEADER (40 bytes)
                bw.Write(Encoding.ASCII.GetBytes("strf"));
                bw.Write(40);
                bw.Write(40);                     // biSize
                bw.Write(Width);
                bw.Write(Height);
                bw.Write((short)1);               // biPlanes
                bw.Write((short)24);              // biBitCount
                bw.Write(0);                      // biCompression BI_RGB
                bw.Write(frameSize);              // biSizeImage
                bw.Write(0);                      // biXPelsPerMeter
                bw.Write(0);                      // biYPelsPerMeter
                bw.Write(0);                      // biClrUsed
                bw.Write(0);                      // biClrImportant

                // LIST movi + idx1
                var index = new uint[FrameCount];
                bw.Write(Encoding.ASCII.GetBytes("LIST"));
                bw.Write(moviPayloadSize);
                bw.Write(Encoding.ASCII.GetBytes("movi"));
                uint offset = 4; // 相对 "movi" 列表类型之后的偏移基准
                for (int f = 0; f < FrameCount; f++)
                {
                    index[f] = offset;
                    bw.Write(Encoding.ASCII.GetBytes("00dc"));
                    bw.Write(frameSize);
                    bw.Write(frames[f]);
                    if ((frameSize % 2) != 0) bw.Write((byte)0);
                    offset += (uint)(8 + frameSize + (frameSize % 2));
                }

                bw.Write(Encoding.ASCII.GetBytes("idx1"));
                bw.Write(FrameCount * 16);
                for (int f = 0; f < FrameCount; f++)
                {
                    bw.Write(Encoding.ASCII.GetBytes("00dc"));
                    bw.Write(0x10); // AVIIF_KEYFRAME
                    bw.Write(index[f]);
                    bw.Write(frameSize);
                }
            }
        }
    }
}
