using System.Text.Json;

namespace GraphVisual
{
    public static class GraphBuilder
    {
        public delegate void Logging(string log);
        public static Logging log = DefaultLogger;

        private static void DefaultLogger(string message) { }
        public static TreeNode? BuildGraphModel(string json)
        {
            if (!IsJsonValid(json)) 
            {
                log("Невалидный JSON");
                return default; 
            }
            try
            {
                var graphRoot = JsonSerializer.Deserialize<GraphJSonNode>(json);
                if (graphRoot == null) return default;
                return CreateGraph(graphRoot);
            }
            catch (Exception ex) 
            {
                log(ex.Message);
                return default;
            }
        }
        public static bool IsJsonValid(string json)
        {
            if (json == null) return false; 
            json = json.Trim();
            return json.StartsWith('{') && json.EndsWith('}');
        }

        private static TreeNode CreateGraph(GraphJSonNode jsonNode) 
        {
            var node = new TreeNode { Title = jsonNode.NodeId.ToString() };
            if (jsonNode.Subs is not null) 
            foreach (var sub in jsonNode.Subs) 
            {
                node.Children.Add(CreateGraph(sub));
            }
            return node;
        }
    }
}
