using Accord.Video;
using Accord.Video.FFMPEG;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
namespace Assistant
{
    public class VideoCapture
    {
        public static bool Recording { get { return m_recording; } }
        private static bool m_recording;
        private static int m_ResX, m_ResY;
        private static ScreenCaptureStream m_videostream;
        private static VideoFileWriter m_filewriter;

        internal static void DisplayTo(ListBox list)
        {
            string path = RazorEnhanced.Settings.General.ReadString("VideoPath");
            if (!Directory.Exists(path))
            {
                path = Assistant.Engine.RootPath;
                RazorEnhanced.Settings.General.WriteString("VideoPath", path);
                global::Assistant.EngineUI.MainWindow.VideoPathTextBox.Text = path;
            }

            list.Items.Clear();
            AddFiles(list, path, "avi");
            AddFiles(list, path, "mp4");
        }

        internal static void AddFiles(ListBox list, string path, string ext)
        {
            if (list.Items.Count >= 500)
                return;

            string[] files = Directory.GetFiles(path, String.Format("*.{0}", ext));
            for (int i = 0; i < files.Length && list.Items.Count < 500; i++)
                list.Items.Add(Path.GetFileName(files[i]));
        }

        internal static bool Record(int fps, int codec)
        {
            // Accord.Video.FFMPEG ships Windows x86 natives only; video
            // recording is not available on macOS.
            return false;
        }

        private static void video_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            m_filewriter.WriteVideoFrame(eventArgs.Frame);
        }

        public static void Stop()
        {
            if (!Assistant.Engine.CDepPresent)
                return;

            try
            {
                if (m_videostream != null)
                {
                    m_videostream.SignalToStop();
                    m_videostream.WaitForStop();
                    m_videostream = null;
                }

                if (m_filewriter != null)
                {
                    m_filewriter.Close();
                    m_filewriter = null;
                }

            }
            catch { }
            m_recording = false;
        }
    }
}
