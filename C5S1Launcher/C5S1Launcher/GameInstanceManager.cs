using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace C5S1Launcher
{
    public class GameInstanceManager
    {
        [DllImport("ntdll.dll", SetLastError = true)]
        private static extern int NtSuspendProcess(IntPtr processHandle);

        public bool isCurrentlyRunning;
        private int gameClientPid;
        private int fnLauncherPid;
        private int eacLauncherPid;
        public GameInstanceManager(string gameFolderPath, string loginUsername, string loginPassword, string serverIp, int serverPort) {
            if (Globals.currentGameInstance != null && Globals.currentGameInstance.isCurrentlyRunning)
            {
                try
                {
                    Process existingGameProcess = Process.GetProcessById(Globals.currentGameInstance.gameClientPid);
                    existingGameProcess.Kill();
                }
                catch{}
            }
            isCurrentlyRunning = true;
            if (!Globals.local) // Local proxy needed
            {
                if (BackendProxy.Instance == null || !BackendProxy.Instance.isRunning)
                {
                    IPAddress? ipAddress = null;
                    try
                    {
                        ipAddress = IPAddress.Parse(serverIp.Trim());
                    }
                    catch
                    {
                        MessageBox.Show("Sorry, but it looks like our servers aren't online right now. Please try again later.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    new BackendProxy(ipAddress, serverPort);
                }
            }
            else // Local proxy not needed, as the target backend is already running locally on the right port
            {
                if (BackendProxy.Instance != null)
                {
                    BackendProxy.Instance.Destroy();
                }
            }

            ProcessStartInfo fnLauncherInfo = new(gameFolderPath + "\\FortniteGame\\Binaries\\Win64\\FortniteLauncher.exe");
            fnLauncherInfo.WorkingDirectory = gameFolderPath + "\\FortniteGame\\Binaries\\Win64";
            Process? fnLauncherProcess = Process.Start(fnLauncherInfo);
            if (fnLauncherProcess != null && !fnLauncherProcess.HasExited)
            {
                NtSuspendProcess(fnLauncherProcess.Handle);
                fnLauncherPid = fnLauncherProcess.Id;
            }
            else
            {
                MessageBox.Show("Failed to launch FortniteLauncher.exe, which is necessary to play the game. Your game folder is probably missing it. Please try re-downloading.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                isCurrentlyRunning = false;
                return;
            }

            ProcessStartInfo eacLauncherInfo = new(gameFolderPath + "\\FortniteGame\\Binaries\\Win64\\FortniteClient-Win64-Shipping_EAC.exe");
            eacLauncherInfo.WorkingDirectory = gameFolderPath + "\\FortniteGame\\Binaries\\Win64";
            Process? eacLauncherProcess = Process.Start(eacLauncherInfo);
            if (eacLauncherProcess != null && !eacLauncherProcess.HasExited)
            {
                NtSuspendProcess(eacLauncherProcess.Handle);
                eacLauncherPid = eacLauncherProcess.Id;
            }
            else
            {
                fnLauncherProcess.Kill();
                MessageBox.Show("Failed to launch FortniteClient-Win64-Shipping_EAC.exe, which is necessary to play the game. Your game folder is probably missing it. Please try re-downloading.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                isCurrentlyRunning = false;
                return;
            }

            ProcessStartInfo gameClientStartInfo = new(gameFolderPath + "\\FortniteGame\\Binaries\\Win64\\FortniteClient-Win64-Shipping.exe", $"-epicapp=Fortnite -epicenv=Prod -epiclocale=en-us -epicportal -skippatchcheck -nobe -fromfl=eac -fltoken=3db3ba5dcbd2e16703f3978d -caldera=eyJhbGciOiJFUzI1NiIsInR5cCI6IkpXVCJ9.eyJhY2NvdW50X2lkIjoiYmU5ZGE1YzJmYmVhNDQwN2IyZjQwZWJhYWQ4NTlhZDQiLCJnZW5lcmF0ZWQiOjE2Mzg3MTcyNzgsImNhbGRlcmFHdWlkIjoiMzgxMGI4NjMtMmE2NS00NDU3LTliNTgtNGRhYjNiNDgyYTg2IiwiYWNQcm92aWRlciI6IkVhc3lBbnRpQ2hlYXQiLCJub3RlcyI6IiIsImZhbGxiYWNrIjpmYWxzZX0.VAWQB67RTxhiWOxx7DBjnzDnXyyEnX7OljJm-j2d88G_WgwQ9wrE6lwMEHZHjBd1ISJdUO1UVUqkfLdU5nofBQ -AUTH_LOGIN={loginUsername}@fortnite.com -AUTH_PASSWORD={loginPassword} -AUTH_TYPE=epic \"\"");
            gameClientStartInfo.WorkingDirectory = gameFolderPath + "\\FortniteGame\\Binaries\\Win64";
            Process? gameProcess = Process.Start(gameClientStartInfo);
            if (gameProcess == null || gameProcess.HasExited)
            {
                fnLauncherProcess.Kill();
                eacLauncherProcess.Kill();
                MessageBox.Show("Failed to launch FortniteClient-Win64-Shipping.exe, which is necessary to play the game. Your game folder is probably missing it. Please try re-downloading.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                isCurrentlyRunning = false;
                return;
            }
            Thread gameWatcherThread = new Thread(() => GameProcessWatcher(gameProcess));
            gameWatcherThread.IsBackground = true;
            gameWatcherThread.Start();
        }

        private void GameProcessWatcher(Process gameProcess)
        {
            while (true)
            {
                if (gameProcess.HasExited)
                {
                    this.Destroy();
                }
                Thread.Sleep(1000);
            }
        }

        public void Destroy()
        {
            if (BackendProxy.Instance != null && BackendProxy.Instance.isRunning)
            {
                BackendProxy.Instance.Destroy();
            }
            try
            {
                Process eacProcess = Process.GetProcessById(this.eacLauncherPid);
                eacProcess.Kill();
            }
            catch { }
            try
            {
                Process fnLauncherProcess = Process.GetProcessById(this.fnLauncherPid);
                fnLauncherProcess.Kill();
            }
            catch { }
            try
            {
                Process fnClientProcess = Process.GetProcessById(this.gameClientPid);
                fnClientProcess.Kill();
            }
            catch { }
            this.isCurrentlyRunning = false;
        }

    }
}
