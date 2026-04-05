using GraphVisual;

namespace MatrixMobile 
{
    public partial class GraphPage : ContentPage
    {
        private TreeNode? _root;
        private List<TreeNode>? _allNodes;
        public TreeDrawable? _treeDrawable;

        private float _scale = 1.0f;

        private bool _isPanning = false;
        private float _panStartX;
        private float _panStartY;
        private float _initialTranslateX;
        private float _initialTranslateY;

        private bool _isPinching = false;
        private float _initialScale;
        private float _initialDistance;
        private PointF _pinchStartPoint1;
        private PointF _pinchStartPoint2;

        public GraphPage()
        {
            InitializeComponent();
            BindingContext = App.ViewModel;
            GraphBuilder.log += Log;
        }

        private void Log(string message)
        {
#pragma warning disable CS0618
            _ = DisplayAlert("Инфо", message, "OK");
#pragma warning restore CS0618
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            JsonEntry.Text = "{\"nodeId\":2882487790,\"subs\":[{\"nodeId\":1527596138,\"subs\":[{\"nodeId\":111111}]}]}";

            graphicsView = App.ViewModel.GraphicsView;
        }

        private List<TreeNode> GetAllNodes(TreeNode root)
        {
            var list = new List<TreeNode>();
            void Traverse(TreeNode node)
            {
                list.Add(node);
                foreach (var c in node.Children)
                    Traverse(c);
            }
            Traverse(root);
            return list;
        }

        private void OnStartInteraction(object sender, TouchEventArgs e)
        {
            var touches = e.Touches;
            if (touches.Length == 1)
            {
                _isPanning = true;
                _isPinching = false;
                _panStartX = (float)touches[0].X;
                _panStartY = (float)touches[0].Y;
                _initialTranslateX = App.ViewModel.TranslateX;
                _initialTranslateY = App.ViewModel.TranslateY;
            }
            else if (touches.Length == 2)
            {
                _isPinching = true;
                _isPanning = false;

                _pinchStartPoint1 = new PointF((float)touches[0].X, (float)touches[0].Y);
                _pinchStartPoint2 = new PointF((float)touches[1].X, (float)touches[1].Y);

                _initialDistance = Distance(_pinchStartPoint1, _pinchStartPoint2);
                _initialScale = _scale;
            }
        }

        private void OnDragInteraction(object sender, TouchEventArgs e)
        {
            var touches = e.Touches;
            if (_isPanning && touches.Length == 1)
            {
                float currentX = (float)touches[0].X;
                float currentY = (float)touches[0].Y;

                float dx = currentX - _panStartX;
                float dy = currentY - _panStartY;

                App.ViewModel.TranslateX = _initialTranslateX + dx;
                App.ViewModel.TranslateY = _initialTranslateY + dy;

                UpdateDrawableTransform();
            }
            else if (_isPinching && touches.Length == 2)
            {
                // Pinch
                var pt1 = new PointF((float)touches[0].X, (float)touches[0].Y);
                var pt2 = new PointF((float)touches[1].X, (float)touches[1].Y);

                float newDistance = Distance(pt1, pt2);
                if (_initialDistance > 0)
                {
                    float scaleFactor = newDistance / _initialDistance;
                    App.ViewModel.Scale = _initialScale * scaleFactor;

                    UpdateDrawableTransform();
                }
            }
        }

        private void OnEndInteraction(object sender, TouchEventArgs e)
        {
            _isPanning = false;
            _isPinching = false;

            var touches = e.Touches;
            if (touches.Length == 1)
            {
                float dx = (float)touches[0].X - _panStartX;
                float dy = (float)touches[0].Y - _panStartY;
                const float tapThreshold = 5f;

                if (Math.Abs(dx) < tapThreshold && Math.Abs(dy) < tapThreshold && _allNodes != null)
                {
                    float tapX = (float)touches[0].X;
                    float tapY = (float)touches[0].Y;

                    float xLogical = (tapX - App.ViewModel.TranslateX) / App.ViewModel.Scale;
                    float yLogical = (tapY - App.ViewModel.TranslateY) / App.ViewModel.Scale;

                    foreach (var node in _allNodes)
                    {
                        var nodeRect = new RectF(
                            node.X - node.Width / 2,
                            node.Y,
                            node.Width,
                            node.Height
                        );
                        if (nodeRect.Contains(xLogical, yLogical))
                        {
#pragma warning disable CS0618
                            _ = DisplayAlert("Нажатие на узел", $"Это данные из: {node.Title}\n {node.Info}", "OK");
#pragma warning restore CS0618
                            break;
                        }
                    }
                }
            }
        }

        private void UpdateDrawableTransform()
        {
            var root = GraphBuilder.BuildGraphModel(App.ViewModel.HexData);
            if (root == null) return;

            _root = root;

            _allNodes = GetAllNodes(_root);

            var layout = new TreeLayout();
            layout.LayoutTree(_root, 300, 50);

            _treeDrawable = new TreeDrawable(_root)
            {
                TranslateX = App.ViewModel.TranslateX,
                TranslateY = App.ViewModel.TranslateY,
                Scale = App.ViewModel.Scale
            };

            App.ViewModel.TreeDrawable = _treeDrawable;
            graphicsView.Drawable = _treeDrawable;
            graphicsView.Invalidate();
        }

        private float Distance(PointF p1, PointF p2)
        {
            float dx = p2.X - p1.X;
            float dy = p2.Y - p1.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private void BuildGraphButton_Clicked(object sender, EventArgs e)
        {
            var root = GraphBuilder.BuildGraphModel(JsonEntry.Text);
            if (root == null) return;

            _root = root;

            var layout = new TreeLayout();
            layout.LayoutTree(_root, 300, 50);

            _allNodes = GetAllNodes(_root);

            _treeDrawable = new TreeDrawable(_root)
            {
                TranslateX = App.ViewModel.TranslateX,
                TranslateY = App.ViewModel.TranslateY,
                Scale = App.ViewModel.Scale
            };

            App.ViewModel.TreeDrawable = _treeDrawable;
            graphicsView.Drawable = _treeDrawable;
            graphicsView.Invalidate();
        }
    }
}
