namespace GraphVisual;
public class TreeNode
{
    public string Title { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public List<TreeNode> Children { get; set; } = new();

    // Координаты и размеры для рисования
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
}