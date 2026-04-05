namespace MatrixMobile
{
    public partial class App : Application
    {
        public static TCPViewModel ViewModel { get; set; } = new TCPViewModel();

        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
