using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Blazorp.PageCreator
{
    public static class StyleDictionaryExporter
    {
        public static string ToCss(JObject styleNode)
        {
            var cssBuilder = new StringBuilder();

            foreach (var node in styleNode["nodes"]!)
            {
                var name = node.First?["name"]?.ToString()?.Replace(" ", "-").ToLower();
                var styleData = node.First?["document"];

                if (styleData?["style"] != null)
                {
                    var style = styleData["style"];
                    cssBuilder.AppendLine($".{name} {{");

                    if (style["fontFamily"] != null)
                        cssBuilder.AppendLine($"  font-family: {style["fontFamily"]};");

                    if (style["fontSize"] != null)
                        cssBuilder.AppendLine($"  font-size: {style["fontSize"]}px;");

                    if (style["fontWeight"] != null)
                        cssBuilder.AppendLine($"  font-weight: {style["fontWeight"]};");

                    if (style["lineHeightPx"] != null)
                        cssBuilder.AppendLine($"  line-height: {style["lineHeightPx"]}px;");

                    cssBuilder.AppendLine("}");
                    cssBuilder.AppendLine();
                }
            }

            return cssBuilder.ToString();
        }
    }
}
