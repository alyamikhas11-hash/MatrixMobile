namespace GraphVisual;

public class TreeLayout
{
    // Заданные размеры и отступы
    private const float HorizontalSpacing = 20f;
    private const float VerticalSpacing = 60f;
    private const float NodeWidth = 100f;
    private const float NodeHeight = 30f;

    /// <summary>
    /// Раскладываем (root) и возвращаем ширину поддерева.
    /// x, y - координаты, где располагаем "центр" узла по X (и верх по Y).
    /// </summary>
    public float LayoutTree(TreeNode node, float x, float y)
    {
        // Задаём размер узла
        node.Width = NodeWidth;
        node.Height = NodeHeight;

        if (node.Children.Count == 0)
        {
            node.X = x;
            node.Y = y;
            return NodeWidth;
        }

        // Суммарная ширина потомков
        float totalChildrenWidth = 0;
        foreach (var child in node.Children)
        {
            float childSubtreeWidth = GetSubtreeWidth(child);
            totalChildrenWidth += childSubtreeWidth + HorizontalSpacing;
        }
        totalChildrenWidth -= HorizontalSpacing; // убрать последний лишний отступ

        // Координата X для левого начала поддерева (детей)
        float childLeftX = x - (totalChildrenWidth / 2);

        // Координата Y для потомков (ниже родителя)
        float childY = y + NodeHeight + VerticalSpacing;

        // Самого родителя ставим в (x, y)
        node.X = x;
        node.Y = y;

        // Раскладываем всех детей
        foreach (var child in node.Children)
        {
            float w = LayoutTree(child, childLeftX + (child.Width / 2), childY);
            childLeftX += w + HorizontalSpacing;
        }

        return Math.Max(NodeWidth, totalChildrenWidth);
    }

    /// <summary>
    /// Получить полную ширину поддерева (для вычисления totalChildrenWidth).
    /// </summary>
    private float GetSubtreeWidth(TreeNode node)
    {
        if (node.Children.Count == 0) return NodeWidth;

        float totalWidth = 0;
        foreach (var child in node.Children)
            totalWidth += GetSubtreeWidth(child) + HorizontalSpacing;

        totalWidth -= HorizontalSpacing;
        return Math.Max(NodeWidth, totalWidth);
    }
}
