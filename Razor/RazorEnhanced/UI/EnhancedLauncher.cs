using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace RazorEnhanced.UI
{
    internal partial class EnhancedLauncher : NativeForm
    {
        private const string m_Title = "Razor Enhanced Launcher";

        public EnhancedLauncher()
        {
            InitializeComponent();
            this.AutoScaleMode = AutoScaleMode.Font;
            MaximizeBox = false;
            this.Text = m_Title;
        }

        private void RefreshGUI()
        {
            var shards = RazorEnhanced.Shard.Read();
            clientFolderLabel.Text = cuoClientLabel.Text = String.Empty;
            m_Tip.SetToolTip(clientFolderLabel, clientFolderLabel.Text);
            m_Tip.SetToolTip(cuoClientLabel, cuoClientLabel.Text);
            launch.Enabled = false;

            foreach (Shard shard in shards)
            {
                if (shard.Selected)
                {
                    shardlistCombobox.SelectedIndex = shardlistCombobox.Items.IndexOf(shard.Description);
                    clientFolderLabel.Text = shard.ClientFolder;
                    m_Tip.SetToolTip(clientFolderLabel, clientFolderLabel.Text);
                    cuoClientLabel.Text = shard.CUOClient;
                    m_Tip.SetToolTip(cuoClientLabel, cuoClientLabel.Text);
                    hostLabel.Text = shard.Host;
                    portLabel.Text = shard.Port.ToString();
                    patchEnc.Checked = shard.PatchEnc;
                    osiEnc.Checked = shard.OSIEnc;
                }
            }

            if (shardlistCombobox.SelectedIndex == -1)
            {
                groupBox2.Enabled = false;
                return;
            }

            groupBox2.Enabled = true;

            string cuoBinary = MacDefaults.ResolveClassicUO(cuoClientLabel.Text);
            bool validClient = Directory.Exists(clientFolderLabel.Text) &&
                               !string.IsNullOrEmpty(cuoBinary) &&
                               File.Exists(cuoBinary);

            var ip = Assistant.Client.Resolve(hostLabel.Text);
            uint port = 0;
            uint.TryParse(portLabel.Text, out port);
            bool validServer = ip != null && ip != System.Net.IPAddress.None && port > 0;

            launch.Enabled = validClient && validServer;
        }

        internal void UpdateGUI()
        {
            portLabel.Text = portLabel.Text.Replace(" ", "");
            uint port;
            UInt32.TryParse(portLabel.Text, out port);

            hostLabel.Text = hostLabel.Text.Replace(" ", "");

            string cuoBinary = MacDefaults.ResolveClassicUO(cuoClientLabel.Text);
            if (!string.IsNullOrEmpty(cuoBinary))
            {
                cuoClientLabel.Text = cuoBinary;
                m_Tip.SetToolTip(cuoClientLabel, cuoClientLabel.Text);
            }

            Shard.Update(shardlistCombobox.Text, Path.Combine(clientFolderLabel.Text, "client.exe"),
                clientFolderLabel.Text, cuoClientLabel.Text, hostLabel.Text, port,
                patchEnc.Checked, osiEnc.Checked, true);

            var shards = Shard.Read();

            shardlistCombobox.Items.Clear();
            foreach (Shard shard in shards)
            {
                shardlistCombobox.Items.Add(shard.Description);
            }

            RefreshGUI();
        }

        private void EnhancedLauncher_Load(object sender, EventArgs e)
        {
            MacDefaults.RepairAllShards(RazorEnhanced.Shard.Read());
            UpdateGUI();
        }

        private void RazorButton1_Click(object sender, EventArgs e)
        {
            EnhancedAgentAddList addshard = new(9);
            addshard.FormClosed += new FormClosedEventHandler(Addshard_refresh);
            addshard.TopMost = true;
            addshard.Show();
        }

        private void Addshard_refresh(object sender, EventArgs e)
        {
            var shards = RazorEnhanced.Shard.Read();

            shardlistCombobox.Items.Clear();
            foreach (Shard shard in shards)
            {
                shardlistCombobox.Items.Add(shard.Description);
            }

            RefreshGUI();
            groupBox2.Enabled = true;
        }

        private void ShardlistCombobox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (shardlistCombobox.SelectedIndex == -1)
                return;

            RazorEnhanced.Shard.UpdateLast(shardlistCombobox.Text);
            var shards = RazorEnhanced.Shard.Read();

            foreach (Shard shard in shards)
            {
                if (shard.Selected)
                {
                    clientFolderLabel.Text = shard.ClientFolder;
                    m_Tip.SetToolTip(clientFolderLabel, clientFolderLabel.Text);
                    cuoClientLabel.Text = shard.CUOClient;
                    m_Tip.SetToolTip(cuoClientLabel, cuoClientLabel.Text);
                    hostLabel.Text = shard.Host;
                    portLabel.Text = shard.Port.ToString();
                    patchEnc.Checked = shard.PatchEnc;
                    osiEnc.Checked = shard.OSIEnc;
                }
            }

            RefreshGUI();
        }

        private void PatchEncy_CheckedChanged(object sender, EventArgs e)
        {
            if (shardlistCombobox.SelectedIndex != -1)
                UpdateGUI();
        }

        private void OsiEnc_CheckedChanged(object sender, EventArgs e)
        {
            if (shardlistCombobox.SelectedIndex != -1)
                UpdateGUI();
        }

        private void ServeraddressT_TextChanged(object sender, EventArgs e)
        {
            if (shardlistCombobox.SelectedIndex != -1)
                UpdateGUI();
        }

        private void ServerportT_TextChanged(object sender, EventArgs e)
        {
            if (shardlistCombobox.SelectedIndex != -1)
                UpdateGUI();
        }

        private void Button1_Click(object sender, EventArgs e)
        {
            RazorEnhanced.UI.NativeFolderBrowserDialog folder = new()
            {
                Description = "Select the Ultima Online data directory (contains client.exe / tiledata.mul)...",
                ShowNewFolderButton = false
            };
            if (Directory.Exists(clientFolderLabel.Text))
                folder.SelectedPath = clientFolderLabel.Text;
            else if (Directory.Exists(MacDefaults.DefaultUOFolder()))
                folder.SelectedPath = MacDefaults.DefaultUOFolder();
            if (folder.ShowDialog() == DialogResult.OK)
            {
                clientFolderLabel.Text = folder.SelectedPath;
                m_Tip.SetToolTip(clientFolderLabel, clientFolderLabel.Text);
                UpdateGUI();
            }
        }

        private void Launch_Click(object sender, EventArgs e)
        {
            RefreshGUI();
            if (!launch.Enabled)
                return;

            UpdateGUI();
            var shards = RazorEnhanced.Shard.Read();
            Shard selected = shards.FirstOrDefault(s => s.Selected);
            if (selected != null)
            {
                Shard.Update(selected.Description, selected.ClientPath,
                             selected.ClientFolder, selected.CUOClient,
                             selected.Host, selected.Port, selected.PatchEnc,
                             selected.OSIEnc, selected.Selected);
            }
        }

        private void Quit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void RazorButton2_Click(object sender, EventArgs e)
        {
            if (shardlistCombobox.Text != String.Empty)
            {
                RazorEnhanced.Shard.Delete(shardlistCombobox.Text);
            }
            UpdateGUI();
        }

        private void CuoClient_Click(object sender, EventArgs e)
        {
            RazorEnhanced.UI.NativeFolderBrowserDialog folder = new()
            {
                Description = "Select the ClassicUO directory (contains ClassicUO.bin.osx)...",
                ShowNewFolderButton = false
            };
            string currentDir = Path.GetDirectoryName(cuoClientLabel.Text);
            if (!string.IsNullOrEmpty(currentDir) && Directory.Exists(currentDir))
                folder.SelectedPath = currentDir;
            else if (Directory.Exists(MacDefaults.DefaultClassicUODirectory()))
                folder.SelectedPath = MacDefaults.DefaultClassicUODirectory();

            if (folder.ShowDialog() == DialogResult.OK)
            {
                string binary = MacDefaults.ResolveClassicUO(folder.SelectedPath);
                if (!string.IsNullOrEmpty(binary))
                {
                    cuoClientLabel.Text = binary;
                    m_Tip.SetToolTip(cuoClientLabel, cuoClientLabel.Text);
                }
                else
                {
                    RE_MessageBox.Show("ClassicUO not found",
                        "Unable to find ClassicUO.bin.osx in:\r\n" + folder.SelectedPath,
                        ok: "Ok", no: null, cancel: null, backColor: null);
                }
            }
            UpdateGUI();
        }
    }
}
