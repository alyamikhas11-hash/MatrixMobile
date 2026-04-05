using GraphVisual;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace MatrixMobile
{
    public class TCPViewModel : INotifyPropertyChanged
    {
        private string _hexData = string.Empty;
        public string HexData
        {
            get => _hexData;
            set
            {
                _hexData = value;
                OnPropertyChanged();
                UpdateGraph(value);
            }
        }

        private GraphicsView _graphicsView;
        public GraphicsView GraphicsView
        {
            get => _graphicsView;
            set
            {
                _graphicsView = value;
                OnPropertyChanged();
            }
        }

        private TreeDrawable? _treeDrawable;
        public TreeDrawable? TreeDrawable
        {
            get => _treeDrawable;
            set
            {
                _treeDrawable = value;
                OnPropertyChanged();
            }
        }

        private float _translateX;
        public float TranslateX
        {
            get => _translateX;
            set
            {
                _translateX = value;
                OnPropertyChanged();
                if (TreeDrawable != null)
                    TreeDrawable.TranslateX = value;
            }
        }

        private float _translateY;
        public float TranslateY
        {
            get => _translateY;
            set
            {
                _translateY = value;
                OnPropertyChanged();
                if (TreeDrawable != null)
                    TreeDrawable.TranslateY = value;
            }
        }

        private float _scale = 1.0f;
        public float Scale
        {
            get => _scale;
            set
            {
                _scale = value;
                OnPropertyChanged();
                if (TreeDrawable != null)
                    TreeDrawable.Scale = value;
            }
        }

        public TCPViewModel()
        {
            _graphicsView = new GraphicsView();
        }

        private void UpdateGraph(string json)
        {
            try
            {
                var root = GraphBuilder.BuildGraphModel(json);
                if (root == null) return;

                var layout = new TreeLayout();
                layout.LayoutTree(root, 300, 50);

                TreeDrawable = new TreeDrawable(root)
                {
                    TranslateX = TranslateX,
                    TranslateY = TranslateY,
                    Scale = Scale
                };

                GraphicsView.Drawable = TreeDrawable;
                GraphicsView.Invalidate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при построении графа: {ex.Message}");
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
