using System.Net.Http.Headers;
using Newtonsoft.Json.Linq;

public class FigmaClient
{
    private readonly string _accessToken;
    private readonly HttpClient _httpClient;

    public FigmaClient(string? accessToken = null)
    {
        _accessToken = accessToken ?? Environment.GetEnvironmentVariable("FIGMA_ACCESS_TOKEN") ?? "figd_C1SUUqRLJFfpztFd3SY92pPDW7RCQqvyBahUeW4I";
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

    // Add new method to get frame by node ID directly
    public async Task<JObject?> GetFrameByNodeIdAsync(string fileKey, string nodeId)
    {
        Console.WriteLine($"🎯 Fetching specific node: {nodeId} from file: {fileKey}");
        
        var framesUrl = $"https://api.figma.com/v1/files/{fileKey}/nodes?ids={nodeId}";

        var response = await _httpClient.GetAsync(framesUrl);
        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine($"❌ Figma API error: {response.StatusCode}");
            var errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"❌ Error details: {errorContent}");
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        var result = JObject.Parse(json);
        
        Console.WriteLine($"✅ Successfully fetched node: {nodeId}");
        return result;
    }

    // Add helper method to extract node ID from Figma URL
    public static string? ExtractNodeIdFromUrl(string figmaUrl)
    {
        if (string.IsNullOrEmpty(figmaUrl))
            return null;

        try
        {
            var uri = new Uri(figmaUrl);
            var query = uri.Query;
            
            // Parse query string manually for .NET compatibility
            var nodeIdMatch = System.Text.RegularExpressions.Regex.Match(query, @"node-id=([^&]+)");
            if (nodeIdMatch.Success)
            {
                var nodeId = nodeIdMatch.Groups[1].Value;
                // Convert from URL format (123-456) to API format (123:456)
                nodeId = nodeId.Replace("-", ":");
                return nodeId;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to parse Figma URL: {ex.Message}");
        }

        return null;
    }

    // Add overload to support both frame name and node ID
    public async Task<JObject?> GetFrameAsync(string fileKey, string? frameName = null, string? nodeId = null)
    {
        if (!string.IsNullOrEmpty(nodeId))
        {
            return await GetFrameByNodeIdAsync(fileKey, nodeId);
        }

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
    public async Task<JObject?> GetNodeByIdAsync(string fileKey, string nodeId)
    {
        // Figma URLs use '-' as separator; the API uses ':'
        var apiNodeId = nodeId.Replace("-", ":");
        var url = $"https://api.figma.com/v1/files/{fileKey}/nodes?ids={apiNodeId}";
        Console.WriteLine($"🔍 Fetching node {apiNodeId} from file {fileKey}");

        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"Failed to fetch node: {response.StatusCode} - {errorContent}");
        }

        var json = await response.Content.ReadAsStringAsync();
        return JObject.Parse(json);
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

    // Add methods for icon export
    public async Task<List<IconInfo>> GetIconsAsync(string fileKey, string? iconFrameName = null, string? nodeId = null, string filterMode = "smart")
    {
        var icons = new List<IconInfo>();
        
        if (!string.IsNullOrEmpty(nodeId))
        {
            // Get icons from specific node ID
            var nodeData = await GetFrameByNodeIdAsync(fileKey, nodeId);
            if (nodeData != null)
            {
                var frameNode = nodeData["nodes"]?[nodeId]?["document"];
                ExtractIconsFromNode(frameNode, icons, "", filterMode);
            }
        }
        else if (!string.IsNullOrEmpty(iconFrameName))
        {
            // Get icons from specific frame
            var frameData = await GetFrameAsync(fileKey, iconFrameName);
            if (frameData != null)
            {
                var frameNode = frameData["nodes"]?.First()?.First()?["document"];
                ExtractIconsFromNode(frameNode, icons, "", filterMode);
            }
        }
        else
        {
            // Scan entire file for icons
            var fileData = await GetFileStructureAsync(fileKey);
            if (fileData != null)
            {
                ExtractIconsFromNode(fileData["document"], icons, "", filterMode);
            }
        }

        Console.WriteLine($"📊 Found {icons.Count} icons using '{filterMode}' filter mode");
        return icons;
    }

    private void ExtractIconsFromNode(JToken? node, List<IconInfo> icons, string parentName = "", string filterMode = "smart")
    {
        if (node == null) return;

        var name = node["name"]?.ToString() ?? "";
        var type = node["type"]?.ToString() ?? "";
        var id = node["id"]?.ToString() ?? "";

        // Check if this node is likely an icon based on various criteria
        if (IsLikelyIcon(node, name, type, filterMode))
        {
            // Use parent name context for better naming
            var iconName = GetMeaningfulIconName(name, parentName, type);
            
            icons.Add(new IconInfo
            {
                Id = id,
                Name = iconName,
                Type = type,
                BoundingBox = ExtractBoundingBox(node)
            });
        }

        // Recursively check children, passing current name as parent context
        if (node["children"] != null)
        {
            foreach (var child in node["children"]!)
            {
                ExtractIconsFromNode(child, icons, name, filterMode);
            }
        }
    }

    private string GetMeaningfulIconName(string nodeName, string parentName, string nodeType)
    {
        var lowerNodeName = nodeName.ToLower();
        var genericNames = new[] { "vector", "shape", "path", "rectangle", "ellipse", "line", "polygon" };
        
        // If the node name is generic, try to use parent context
        if (genericNames.Any(generic => lowerNodeName.Contains(generic) || lowerNodeName == generic))
        {
            if (!string.IsNullOrWhiteSpace(parentName))
            {
                var sanitizedParent = SanitizeIconName(parentName);
                if (!string.IsNullOrWhiteSpace(sanitizedParent) && sanitizedParent != "icon")
                {
                    return sanitizedParent;
                }
            }
            
            // If parent is also generic, create a name based on type and position
            return $"{nodeType.ToLower()}-icon";
        }
        
        return SanitizeIconName(nodeName);
    }

    private bool IsLikelyIcon(JToken node, string name, string type, string filterMode = "smart")
    {
        // Check common icon indicators
        var lowerName = name.ToLower();
        var iconKeywords = new[] { "icon", "ico", "symbol", "glyph", "pictogram" };
        var hasIconKeyword = iconKeywords.Any(keyword => lowerName.Contains(keyword));

        // Check size constraints (icons are typically square and small)
        var bounds = node["absoluteBoundingBox"];
        var width = bounds?["width"]?.ToObject<double>() ?? 0;
        var height = bounds?["height"]?.ToObject<double>() ?? 0;
        var isSquareish = Math.Abs(width - height) <= Math.Max(width, height) * 0.2; // Allow 20% variance
        var isReasonableSize = width >= 8 && width <= 200 && height >= 8 && height <= 200;

        // Check if it's a vector or has vector-like properties
        var isVector = type == "VECTOR" || type == "BOOLEAN_OPERATION" || type == "STAR" || type == "POLYGON";
        var hasVectorFills = node["fills"]?.Any(f => f["type"]?.ToString() == "SOLID") == true;

        // Exclude generic/meaningless names
        var genericNames = new[] { "vector", "shape", "path", "rectangle", "ellipse", "line", "polygon" };
        var isGenericName = genericNames.Any(generic => lowerName.Contains(generic) || lowerName == generic);

        // Only include if it has a meaningful name OR explicit icon keywords
        var hasMeaningfulName = !isGenericName && !string.IsNullOrWhiteSpace(name) && name.Length > 2;

        // Apply different filtering strategies based on mode
        return filterMode switch
        {
            "all" => isVector && isReasonableSize, // Include everything that could be an icon
            
            "components-only" => type == "COMPONENT" && isSquareish && isReasonableSize,
            
            "named-only" => hasMeaningfulName && 
                          (isVector && isSquareish && isReasonableSize || 
                           type == "COMPONENT" && isSquareish && isReasonableSize),
            
            "smart" or _ => (hasIconKeyword || hasMeaningfulName) && 
                           (isVector && isSquareish && isReasonableSize ||
                            type == "COMPONENT" && isSquareish && isReasonableSize && hasVectorFills)
        };
    }

    private BoundingBox ExtractBoundingBox(JToken node)
    {
        var bounds = node["absoluteBoundingBox"];
        return new BoundingBox
        {
            X = bounds?["x"]?.ToObject<double>() ?? 0,
            Y = bounds?["y"]?.ToObject<double>() ?? 0,
            Width = bounds?["width"]?.ToObject<double>() ?? 24,
            Height = bounds?["height"]?.ToObject<double>() ?? 24
        };
    }

    private string SanitizeIconName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "icon";

        // Remove common icon prefixes/suffixes
        var sanitized = name
            .Replace("icon-", "")
            .Replace("ico-", "")
            .Replace("-icon", "")
            .Replace("-ico", "")
            .Replace("Icon", "")
            .Replace("icon", "")
            .Trim();

        // Apply general sanitization
        sanitized = sanitized
            .Replace(" ", "-")
            .Replace("_", "-")
            .ToLower();

        // Remove invalid characters for file names
        var invalidChars = Path.GetInvalidFileNameChars();
        foreach (var c in invalidChars)
        {
            sanitized = sanitized.Replace(c.ToString(), "");
        }

        return string.IsNullOrWhiteSpace(sanitized) ? "icon" : sanitized;
    }

    public async Task<JObject?> GetImageExportsAsync(string fileKey, IEnumerable<string> nodeIds, string format = "svg", double scale = 1.0)
    {
        var idsParam = string.Join(",", nodeIds);
        var url = $"https://api.figma.com/v1/images/{fileKey}?ids={idsParam}&format={format}&scale={scale}";
        
        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"❌ Failed to get image exports: {response.StatusCode} - {errorContent}");
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        return JObject.Parse(json);
    }

    public async Task<byte[]?> DownloadImageAsync(string imageUrl)
    {
        try
        {
            var response = await _httpClient.GetAsync(imageUrl);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsByteArrayAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Failed to download image: {ex.Message}");
        }
        return null;
    }
}

// Supporting classes for icon export
public class IconInfo
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public BoundingBox BoundingBox { get; set; } = new();
}

public class BoundingBox
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}

