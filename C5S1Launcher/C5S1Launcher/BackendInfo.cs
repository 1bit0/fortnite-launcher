using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace C5S1Launcher
{
    internal class BackendInfo
    {
        public string ipAddress;
        public int port;
        public BackendInfo(string ipAddress, int port)
        {
            this.ipAddress = ipAddress;
            this.port = port;
        }
    }
}
