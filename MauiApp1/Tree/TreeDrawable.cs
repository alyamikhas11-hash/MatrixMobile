namespace GraphVisual;

public class TreeDrawable : IDrawable
{
    private TreeNode _root;

    // Параметры "камеры"
    public float TranslateX { get; set; }
    public float TranslateY { get; set; }
    public float Scale { get; set; } = 1.0f;

    public TreeDrawable(TreeNode root)
    {
        _root = root;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        // Сохраняем состояние
        canvas.SaveState();

        // Применяем смещение + масштаб
        canvas.Translate(TranslateX, TranslateY);
        canvas.Scale(Scale, Scale);

        // Рисуем все рёбра и узлы
        DrawEdges(canvas, _root);
        DrawNodes(canvas, _root);

        // Восстанавливаем
        canvas.RestoreState();
    }

    private void DrawEdges(ICanvas canvas, TreeNode node)
    {
        foreach (var child in node.Children)
        {
            canvas.StrokeColor = Colors.Gray;
            canvas.StrokeSize = 2;
            // Линия от "низа" родителя к "верху" ребёнка
            canvas.DrawLine(
                node.X,
                node.Y + node.Height,
                child.X,
                child.Y
            );
            DrawEdges(canvas, child);
        }
    }

    private void DrawNodes(ICanvas canvas, TreeNode node)
    {
        canvas.FillColor = Colors.LightBlue;
        // Предположим, X - центр по горизонтали, Y - верх узла
        canvas.FillRoundedRectangle(
            node.X - node.Width / 2,
            node.Y,
            node.Width,
            node.Height,
            6
        );

        // Текст
        canvas.FontColor = Colors.Black;
        canvas.FontSize = 14;
        var rect = new RectF(
            node.X - node.Width / 2,
            node.Y,
            node.Width,
            node.Height
        );
        canvas.DrawString(node.Title, rect, HorizontalAlignment.Center, VerticalAlignment.Center);

        foreach (var child in node.Children)
            DrawNodes(canvas, child);
    }
}
