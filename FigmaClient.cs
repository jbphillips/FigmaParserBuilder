using System.Net.Http.Headers;
using Newtonsoft.Json.Linq;

public class FigmaClient
{
    private readonly string _accessToken;
    private readonly HttpClient _httpClient;

    public FigmaClient()
    {
        _accessToken = "figd_ihLzet9nHlG6TY_9zbd21X6frXJO9KvWBj7sRKNC";
        _httpClient = new HttpClient();
        
        // Debug: Print token info
        Console.WriteLine($"🔑 Using token: {_accessToken.Substring(0, 10)}...");
        
        // Try different header formats
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("X-Figma-Token", _accessToken);
    }

    public async Task<JObject?> GetFrameAsync(string fileKey, string frameName)
    {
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

        Console.WriteLine($"🔍 Looking for frame: '{frameName}'");

        // Debug: Print ALL frames recursively
        var canvas = doc["document"]?["children"]?.FirstOrDefault();
        if (canvas != null)
        {
            Console.WriteLine("📋 All available frames and components (recursive):");
            PrintAllFramesRecursively(canvas, 0);
        }

        // Search for frame recursively in all children
        var frameId = FindFrameRecursively(canvas, frameName);
        
        if (string.IsNullOrEmpty(frameId))
        {
            throw new Exception($"Frame '{frameName}' not found. Check the available frames listed above.");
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
}

