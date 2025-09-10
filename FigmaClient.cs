using System.Net.Http.Headers;
using Newtonsoft.Json.Linq;

public class FigmaClient
{
    private readonly string _accessToken;
    private readonly HttpClient _httpClient;

    public FigmaClient(string? accessToken = null)
    {
        _accessToken = accessToken ?? Environment.GetEnvironmentVariable("FIGMA_ACCESS_TOKEN") ?? "figd_ihLzet9nHlG6TY_9zbd21X6frXJO9KvWBj7sRKNC";
        _httpClient = new HttpClient();
        
        // Configure headers
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("X-Figma-Token", _accessToken);
    }

    public async Task<JObject?> GetFrameAsync(string fileKey, string frameName)
    {
        if (string.IsNullOrEmpty(frameName))
        {
            // Return full file structure for discovery
            return await GetFileStructureAsync(fileKey);
        }

        var frameId = await GetFrameId(fileKey, frameName);
        var framesUrl = $"https://api.figma.com/v1/files/{fileKey}/nodes?ids={frameId}";

        var response = await _httpClient.GetAsync(framesUrl);
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"❌ Figma API error: {response.StatusCode}");
            var errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"❌ Error details: {errorContent}");
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        return JObject.Parse(json);
    }

    private async Task<JObject?> GetFileStructureAsync(string fileKey)
    {
        var fileUrl = $"https://api.figma.com/v1/files/{fileKey}";
        var response = await _httpClient.GetAsync(fileUrl);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"Failed to fetch file: {response.StatusCode} - {errorContent}");
        }

        var content = await response.Content.ReadAsStringAsync();
        return JObject.Parse(content);
    }

    private async Task<string> GetFrameId(string fileKey, string frameName)
    {
        var fileUrl = $"https://api.figma.com/v1/files/{fileKey}";
        Console.WriteLine($"🔍 Fetching file structure from: {fileUrl}");
        Console.WriteLine($"🔍 File key: {fileKey}");

        var response = await _httpClient.GetAsync(fileUrl);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"Failed to fetch file: {response.StatusCode} - {errorContent}");
        }

        var content = await response.Content.ReadAsStringAsync();
        var doc = JObject.Parse(content);

        // Find the "App" frame at the top level
        var topLevelFrames = doc["document"]?["children"];
        var appFrame = topLevelFrames?.FirstOrDefault(f => f["name"]?.ToString() == "App");

        if (appFrame == null)
        {
            throw new Exception("Top-level frame 'App' not found. Please check your Figma file structure.");
        }

        Console.WriteLine("📋 All available frames and components under 'App' (recursive):");
        PrintAllFramesRecursively(appFrame, 0);

        // Search for the requested frame recursively under "App"
        var frameId = FindFrameRecursively(appFrame, frameName);

        if (string.IsNullOrEmpty(frameId))
        {
            throw new Exception($"Frame '{frameName}' not found under 'App'. Check the available frames listed above.");
        }

        Console.WriteLine($"✅ Found frame '{frameName}' with ID: {frameId}");
        return frameId;
    }

    private void PrintAllFramesRecursively(JToken? node, int depth)
    {
        if (node == null) return;

        var indent = new string(' ', depth * 2);
        var name = node["name"]?.ToString();
        var type = node["type"]?.ToString();
        var id = node["id"]?.ToString();
        
        // Print this node
        Console.WriteLine($"{indent}- Name: '{name}' | Type: {type} | ID: {id}");

        // Print children recursively
        if (node["children"] != null)
        {
            foreach (var child in node["children"]!)
            {
                PrintAllFramesRecursively(child, depth + 1);
            }
        }
    }

    private string? FindFrameRecursively(JToken? node, string frameName)
    {
        if (node == null) return null;

        // Check if this node matches
        if (node["name"]?.ToString() == frameName)
        {
            return node["id"]?.ToString();
        }

        // Search in children
        if (node["children"] != null)
        {
            foreach (var child in node["children"]!)
            {
                var result = FindFrameRecursively(child, frameName);
                if (!string.IsNullOrEmpty(result))
                {
                    return result;
                }
            }
        }

        return null;
    }
    public async Task<JObject?> GetGlobalStylesAsync(string fileKey)
    {
        var url = $"https://api.figma.com/v1/files/{fileKey}";
        var response = await _httpClient.GetAsync(url);
        var json = await response.Content.ReadAsStringAsync();
        var doc = JObject.Parse(json);

        var styles = doc["styles"];
        return styles as JObject;
    }

    public async Task<JObject?> GetStyleNodesAsync(string fileKey, IEnumerable<string> styleIds)
    {
        var idsParam = string.Join(",", styleIds);
        var url = $"https://api.figma.com/v1/files/{fileKey}/nodes?ids={idsParam}";
        var response = await _httpClient.GetAsync(url);
        var json = await response.Content.ReadAsStringAsync();
        return JObject.Parse(json);
    }
}

