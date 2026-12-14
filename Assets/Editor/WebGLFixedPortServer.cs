using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[InitializeOnLoad]
[NoAutoStaticsCleanup]
public static class WebGLFixedPortServer
{
    private const int Port = 60569;
    private const string ServerUrl = "http://localhost:60569/";
    private static TcpListener ipv4Listener;
    private static TcpListener ipv6Listener;

    static WebGLFixedPortServer()
    {
        EditorApplication.quitting += StopServer;
        AssemblyReloadEvents.beforeAssemblyReload += StopServer;
    }

    [MenuItem("Tools/WebGL/Build and Run on Fixed Port (60569)")]
    private static void BuildAndRun()
    {
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
            {
                scenes.Add(scene.path);
            }
        }

        if (scenes.Count == 0)
        {
            EditorUtility.DisplayDialog("WebGL Build", "No enabled scenes are configured in Build Settings.", "OK");
            return;
        }

        var projectRoot = Directory.GetParent(Application.dataPath).FullName;
        var buildDirectory = Path.Combine(projectRoot, "Build");
        Directory.CreateDirectory(buildDirectory);

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = buildDirectory,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"WebGL build failed: {report.summary.result}");
            return;
        }

        StartServer(buildDirectory);
    }

    [MenuItem("Tools/WebGL/Serve Existing Build on Fixed Port (60569)")]
    private static void ServeExistingBuild()
    {
        var projectRoot = Directory.GetParent(Application.dataPath).FullName;
        StartServer(Path.Combine(projectRoot, "Build"));
    }

    [MenuItem("Tools/WebGL/Stop Fixed Port Server")]
    private static void StopServer()
    {
        var currentIpv4Listener = ipv4Listener;
        var currentIpv6Listener = ipv6Listener;
        ipv4Listener = null;
        ipv6Listener = null;
        if (currentIpv4Listener == null && currentIpv6Listener == null)
        {
            return;
        }

        currentIpv4Listener?.Stop();
        currentIpv6Listener?.Stop();
        Debug.Log("Stopped the WebGL server on port 60569.");
    }

    private static void StartServer(string buildDirectory)
    {
        var indexPath = Path.Combine(buildDirectory, "index.html");
        if (!File.Exists(indexPath))
        {
            EditorUtility.DisplayDialog("WebGL Build Not Found",
                $"Could not find index.html in:\n{buildDirectory}\n\nBuild the WebGL player first.", "OK");
            return;
        }

        if (ipv4Listener == null && ipv6Listener == null)
        {
            var newIpv4Listener = new TcpListener(System.Net.IPAddress.Loopback, Port);
            try
            {
                newIpv4Listener.Start();
            }
            catch (SocketException exception)
            {
                newIpv4Listener.Stop();
                EditorUtility.DisplayDialog("WebGL Server Port Unavailable",
                    $"Port {Port} is already in use. Close the other server and try again.\n\n{exception.Message}",
                    "OK");
                return;
            }

            ipv4Listener = newIpv4Listener;
            var root = Path.GetFullPath(buildDirectory);
            StartAcceptThread(newIpv4Listener, root);

            var newIpv6Listener = new TcpListener(System.Net.IPAddress.IPv6Loopback, Port);
            try
            {
                newIpv6Listener.Start();
                ipv6Listener = newIpv6Listener;
                StartAcceptThread(newIpv6Listener, root);
            }
            catch (SocketException)
            {
                newIpv6Listener.Stop();
            }

            Debug.Log($"Serving WebGL build at {ServerUrl}");
        }

        Application.OpenURL(ServerUrl);
    }

    private static void AcceptClients(TcpListener activeListener, string buildDirectory)
    {
        while (true)
        {
            TcpClient client;
            try
            {
                client = activeListener.AcceptTcpClient();
            }
            catch (SocketException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ServeRequest(client, buildDirectory);
                }
                catch (IOException)
                {
                    client.Close();
                }
                catch (SocketException)
                {
                    client.Close();
                }
                catch (Exception)
                {
                    client.Close();
                }
            });
        }
    }

    private static void StartAcceptThread(TcpListener activeListener, string buildDirectory)
    {
        var thread = new Thread(() => AcceptClients(activeListener, buildDirectory))
        {
            IsBackground = true,
            Name = "Unity WebGL Fixed Port Server"
        };
        thread.Start();
    }

    private static void ServeRequest(TcpClient client, string buildDirectory)
    {
        using (client)
        {
            var stream = client.GetStream();
            using (var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true))
            {
                var requestLine = reader.ReadLine();
                if (string.IsNullOrEmpty(requestLine))
                {
                    return;
                }

                var requestParts = requestLine.Split(' ');
                if (requestParts.Length < 2 || (requestParts[0] != "GET" && requestParts[0] != "HEAD"))
                {
                    WriteTextResponse(stream, "405 Method Not Allowed", "Only GET and HEAD are supported.");
                    return;
                }

                string headerLine;
                do
                {
                    headerLine = reader.ReadLine();
                } while (!string.IsNullOrEmpty(headerLine));

                string filePath;
                try
                {
                    var requestUri = new Uri(new Uri(ServerUrl), requestParts[1]);
                    var relativePath = Uri.UnescapeDataString(requestUri.AbsolutePath.TrimStart('/'));
                    if (string.IsNullOrEmpty(relativePath))
                    {
                        relativePath = "index.html";
                    }

                    filePath = Path.GetFullPath(Path.Combine(buildDirectory,
                        relativePath.Replace('/', Path.DirectorySeparatorChar)));
                    var rootPrefix = buildDirectory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (!filePath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        WriteTextResponse(stream, "403 Forbidden", "Forbidden.");
                        return;
                    }

                    if (Directory.Exists(filePath))
                    {
                        filePath = Path.Combine(filePath, "index.html");
                    }
                }
                catch (UriFormatException)
                {
                    WriteTextResponse(stream, "400 Bad Request", "Invalid request path.");
                    return;
                }

                if (!File.Exists(filePath))
                {
                    WriteTextResponse(stream, "404 Not Found", "Not found.");
                    return;
                }

                using (var file = File.OpenRead(filePath))
                {
                    var headers = $"HTTP/1.1 200 OK\r\nContent-Type: {GetContentType(filePath)}\r\n" +
                                  $"Content-Length: {file.Length}\r\nConnection: close\r\n\r\n";
                    var headerBytes = Encoding.ASCII.GetBytes(headers);
                    stream.Write(headerBytes, 0, headerBytes.Length);
                    if (requestParts[0] == "GET")
                    {
                        file.CopyTo(stream);
                    }
                }
            }
        }
    }

    private static void WriteTextResponse(NetworkStream stream, string status, string message)
    {
        var body = Encoding.UTF8.GetBytes(message);
        var headers = $"HTTP/1.1 {status}\r\nContent-Type: text/plain; charset=utf-8\r\n" +
                      $"Content-Length: {body.Length}\r\nConnection: close\r\n\r\n";
        var headerBytes = Encoding.ASCII.GetBytes(headers);
        stream.Write(headerBytes, 0, headerBytes.Length);
        stream.Write(body, 0, body.Length);
    }

    private static string GetContentType(string filePath)
    {
        switch (Path.GetExtension(filePath).ToLowerInvariant())
        {
            case ".css": return "text/css";
            case ".data": return "application/octet-stream";
            case ".html": return "text/html; charset=utf-8";
            case ".ico": return "image/x-icon";
            case ".js": return "application/javascript";
            case ".json": return "application/json";
            case ".png": return "image/png";
            case ".svg": return "image/svg+xml";
            case ".wasm": return "application/wasm";
            default: return "application/octet-stream";
        }
    }
}