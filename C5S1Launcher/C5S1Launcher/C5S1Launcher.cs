using System.Diagnostics;
using System.Net;

namespace C5S1Launcher
{
    public partial class C5S1Launcher : Form
    {

        public C5S1Launcher()
        {
            InitializeComponent();
            BackendInfo? fetchedBackendInfo = BackendProxy.fetchBackendInfo();
            if (fetchedBackendInfo != null)
            {
                Globals.backendInfo = fetchedBackendInfo;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (textBox2.Text.Trim().Length < 3 || UsernameContainsBadCharacters(textBox2.Text.Trim()))
            {
                MessageBox.Show("Username must be at least 3 characters and can only contain letters, numbers, and underscores.", "Invalid Username", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (Globals.currentGameInstance != null)
            {
                if (Globals.currentGameInstance.isCurrentlyRunning)
                {
                    DialogResult userChoice = MessageBox.Show("The game is already running. Are you sure you want to launch it again? (This will automatically close the existing instance if you click Yes)", "Game Already Running", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (userChoice != DialogResult.Yes)
                    {
                        return;
                    }
                }
            }
            // Launch game
            if (Globals.backendInfo == null)
            {
                try
                {
                    Globals.backendInfo = BackendProxy.fetchBackendInfo();
                    IPAddress.Parse(Globals.backendInfo.ipAddress);
                    if (Globals.backendInfo.port < 1 || Globals.backendInfo.port > 65535)
                    {
                        MessageBox.Show("Unable to connect to the server. Please try again later", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }
                catch
                {
                    MessageBox.Show("Unable to connect to the server. Please try again later", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            new GameInstanceManager(Directory.GetCurrentDirectory(), textBox2.Text.Trim(), "password123", Globals.backendInfo.ipAddress, Globals.backendInfo.port);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            int pingResult = BackendProxy.TestRemoteBackend("127.0.0.1", 3551);
            if (pingResult == -1)
            {
                label1.Text = "Server Status: Unreachable. Please try playing again later.";
            }
            else
            {
                label1.Text = $"Server Status: Online (Response time: {pingResult.ToString()} ms)";
            }
        }

        bool UsernameContainsBadCharacters(string username)
        {
            string allowedChars = "abcdefghijklmnopqrstuvwxyz1234567890_";
            foreach (char c in username.ToLower())
            {
                if (!allowedChars.Contains(c))
                {
                    return true;
                }
            }
            return false;
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void C5S1Launcher_Load(object sender, EventArgs e)
        {
            if (Properties.Settings.Default.Username != null)
            {
                textBox2.Text = Properties.Settings.Default.Username;
            }
            Globals.local = File.Exists(Directory.GetCurrentDirectory() + "\\local.txt");
        }

        private void C5S1Launcher_FormClosing(object sender, EventArgs e)
        {
            Properties.Settings.Default.Save();
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            Properties.Settings.Default.Username = textBox2.Text;
        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/plooshi/Tellurium") { UseShellExecute = true });

        }

        private void linkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/Ralzify/Magnesium") { UseShellExecute = true });

        }

        private void linkLabel3_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/Ducki67/Voltronite-fork1") { UseShellExecute = true });
        }

        private void linkLabel4_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo("https://github.com/Milxnor/Reboot-Launcher") { UseShellExecute = true });
        }
    }
}
