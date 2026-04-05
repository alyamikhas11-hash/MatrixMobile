using System.Text.Json.Serialization;

namespace GraphVisual
{
    internal class GraphJSonNode
    {
        [JsonPropertyName("nodeId")]
        public long NodeId { get; set; }

        [JsonPropertyName("subs")]
        public List<GraphJSonNode>? Subs { get; set; }
    }
}
