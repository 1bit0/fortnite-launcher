using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Specialized;
using System.Text.Json;

namespace C5S1Launcher
{
    internal class BackendProxy
    {
        private static int localPort = 3551; // The redirector DLL's target port


        public static BackendProxy? Instance = null;

        public bool isRunning { get; private set; }
        private HttpListener listener;
        private Thread listenerHandlerThread;
        private IPAddress remoteIp;
        private int remotePort;

        private bool stopListening = false;

        

        public BackendProxy(IPAddress targetIp, int targetPort)
        {
            if (Instance != null)
            {
                Instance.Destroy();
            }
            Instance = this;
            listener = new HttpListener();
            remoteIp = targetIp;
            remotePort = targetPort;
            listenerHandlerThread = new Thread(ListenerHandler);
            listenerHandlerThread.IsBackground = true;
            listenerHandlerThread.Start();
            isRunning = true;
        }

        public static int TestRemoteBackend(string serverIp, int port)
        {
            // Ensure IP is valid
            try
            {
                IPAddress.Parse(serverIp);
            }
            catch
            {
                return -1;
            }

            // Ensure port is valid
            if (port < 0 || port > 65535)
            {
                return -1;
            }


            try
            {
                HttpClient client = new HttpClient();
                HttpRequestMessage request = new(HttpMethod.Get, $"http://{serverIp}:{port}/ping");
                long timeBeforeResponse = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var response = client.Send(request);
                string responseContent = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                PingResponse? deserializedResponse = JsonSerializer.Deserialize<PingResponse>(responseContent, new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true });
                if (deserializedResponse != null)
                {
                    return (int)(deserializedResponse.timestamp - timeBeforeResponse);
                }
            }
            catch
            {
                return -1;
            }
            return -1;
        }

        public static BackendInfo? fetchBackendInfo()
        {
            HttpClient client = new();
            HttpRequestMessage request = new(HttpMethod.Get, "https://pastebin.com/raw/weXM892P");
            string[] data = { };
            try
            {
                HttpResponseMessage response = client.Send(request);
                if (response.Content == null || !response.IsSuccessStatusCode)
                {
                    return null;
                }
                data = response.Content.ReadAsStringAsync().GetAwaiter().GetResult().Trim().Split(":");
            }
            catch
            {
                MessageBox.Show("Failed to fetch server info. Please check your internet connection. If you are connected and this happens again, you may need to update your launcher.");
            }
            

            IPAddress ip;
            int port;
            try
            {
                port = int.Parse(data[1]);
                ip = IPAddress.Parse(data[0]);
            }
            catch {
                return null;
            }
            return new BackendInfo(ip.ToString(), port);
        }

        public void ListenerHandler()
        {
            try
            {
                listener.Prefixes.Add($"http://127.0.0.1:{localPort}/");
                listener.Start();
            }
            catch (Exception e)
            {
                MessageBox.Show("Failed to start local proxy (necessary to connect to the backend). This could be caused by something else on your computer listening on port 3551.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                if (Globals.currentGameInstance != null && Globals.currentGameInstance.isCurrentlyRunning)
                {
                    Globals.currentGameInstance.Destroy();
                }
            }
            HttpClient remoteRequestClient = new();
            while (!stopListening)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();
                    if (context != null)
                    {
                        // Receive request from Fortnite
                        HttpListenerRequest request = context.Request;

                        HttpListenerResponse response = context.Response;

                        string requestPathAndQuery = request.Url.PathAndQuery;

                        string method = request.HttpMethod;

                        NameValueCollection headers = request.Headers;

                        string? body = null;
                        if (request.HasEntityBody)
                        {
                            body = new StreamReader(request.InputStream, request.ContentEncoding).ReadToEnd();
                        }


                        // Send request to remote backend
                        HttpRequestMessage requestMessage = new();

                        requestMessage.Method = new HttpMethod(method);

                        requestMessage.RequestUri = new Uri($"http://{remoteIp.ToString()}:{remotePort}{requestPathAndQuery}");

                        foreach (string? key in headers.AllKeys)
                        {
                            if (key == null)
                            {
                                continue;
                            }
                            requestMessage.Headers.Add(key, headers[key]);
                        }

                        if (body != null)
                        {
                            requestMessage.Content = new StreamContent(request.InputStream);
                        }

                        HttpResponseMessage remoteResponse = remoteRequestClient.Send(requestMessage);


                        // Return response from remote backend to Fortnite
                        response.StatusCode = (int)remoteResponse.StatusCode;
                        foreach (var header in remoteResponse.Headers)
                        {
                            foreach (string value in header.Value)
                            {
                                response.Headers.Add(header.Key, value);
                            }
                        }
                        if (remoteResponse.Content != null)
                        {
                            remoteResponse.Content.ReadAsStream().CopyTo(response.OutputStream);
                        }
                        response.Close();

                        
                    }
                }
                catch (HttpListenerException e) when (!listener.IsListening)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (Exception e)
                {
                    //Log error here (this is caused by anything other than the listener being disposed)
                    continue;
                }
            }
        }

        public void Destroy()
        {
            stopListening = true;
            listener.Close();
            isRunning = false;
        }
        class PingResponse
        {
            public string message;
            public long timestamp;
            public PingResponse(string message, long timestamp)
            {
                this.message = message;
                this.timestamp = timestamp;
            }
        }
    }
}
