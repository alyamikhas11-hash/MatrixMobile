using System.Runtime.InteropServices;
using MatrixMobile.Protocols;
using MatrixMobile.Protocols.Crc;
using MatrixMobile.Protocols.ECONOM_WATER;
using MatrixMobile.Protocols.SANEXT;

namespace MatrixMobile
{
    public partial class MainPage : ContentPage
    {
        private readonly TcpBridge _bridge;

        // Протоколы
        private readonly MercuryProtocol _mercuryProtocol = new();
        private int _selectedProtocol = -1; // 0=SANEXT, 1=Mercury, 2=ECONOM_WATER



        public MainPage()
        {
            InitializeComponent();


            BindingContext = App.ViewModel;

            var serverAddress = "";
            var serverPort = "";

            // Загружаем сохранённый порт слушания
            var localPort = Preferences.Get("ListenPort", 5010);

            _bridge = new TcpBridge(localPort);
            _bridge.SerServerPort(serverPort);
            _bridge.SetServerAddress(serverAddress);
            _bridge.EnableAutoReconnect = false;

            _bridge.LogReceived += OnLogReceived;
            _bridge.ClientConnectionStatusChanged += OnClientConnectionStatusChanged;
            _bridge.ServerConnectionStatusChanged += OnServerConnectionStatusChanged;
            _bridge.RawBytesFromClient += OnRawBytesFromClient;

            // Инициализация UI с текущими значениями
            ListenPortEntry.Text = localPort.ToString();
            ProtocolPicker.SelectedIndex = 2; // ЭКОНОМ ВОДА по умолчанию
        }



        private void OnDataReceived(string data)
        {
            App.ViewModel.HexData = data;
        }

        private void OnLogReceived(string msg)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                HexDataLabel.Text += msg + " \n ";
            });
        }

        /// <summary>
        /// Обработка сырых байтов от клиента — парсинг ответа по выбранному протоколу.
        /// </summary>
        private void OnRawBytesFromClient(byte[] data)
        {
            try
            {
                switch (_selectedProtocol)
                {
                    case 0: // SANEXT/ЭКОНОМ
                        var sanextProcessor = new SanextResponseProcessor();
                        sanextProcessor.ProcessResponse(data, (msg) =>
                        {
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] [ПАРСИНГ SANEXT] {msg} \n ";
                            });
                        });
                        break;

                    case 1: // Меркурий 206/204
                        var parseResult = _mercuryProtocol.TryParseTimeResponse(data);
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] [ПАРСИНГ Меркурий] {parseResult} \n ";
                        });
                        break;

                    case 2: // ЭКОНОМ ВОДА
                        var economProcessor = new EconomWaterResponseProcessor();
                        economProcessor.ProcessResponse(data, (msg) =>
                        {
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] [ПАРСИНГ ЭКОНОМ ВОДА] {msg} \n ";
                            });
                        });
                        break;

                    default:
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] [ПАРСИНГ] Протокол не выбран \n ";
                        });
                        break;
                }
            }
            catch (Exception ex)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] [Ошибка парсинга] {ex.Message} \n ";
                });
            }
        }

        private void OnClientConnectionStatusChanged(bool isConnected)
        {
            string log;
            string status;

            if (isConnected)
            {
                log = "[Client connected]\n ";
                status = "Клиент подключился";
                ClientStatusLabel.TextColor = Color.FromArgb("#00FF00");
            }
            else
            {
                log = "[Client disconnected]\n ";
                status = "Клиент отключился";
                ClientStatusLabel.TextColor = Color.FromArgb("#FF0000");
            }
            MainThread.BeginInvokeOnMainThread(() =>
            {
                HexDataLabel.Text += log;
                ClientStatusLabel.Text = status;
            });
        }

        private void OnServerConnectionStatusChanged(bool isConnected)
        {
            string log;
            string status;

            if (isConnected)
            {
                log = "[Server connected]\n ";
                status = "Сервер подключился";
                ServerStatusLabel.TextColor = Color.FromArgb("#00FF00");
            }
            else
            {
                log = "[Server disconnected]\n ";
                status = "Сервер отключился";
                ServerStatusLabel.TextColor = Color.FromArgb("#FF0000");
            }
            MainThread.BeginInvokeOnMainThread(() =>
            {
                HexDataLabel.Text += log;
                ServerStatusLabel.Text = status;

                // Блокировка/разблокировка ручной отправки команд
                UpdateCommandSectionEnabled(!isConnected);
            });
        }

        /// <summary>
        /// Блокирует или разблокирует секцию формирования и отправки команд.
        /// При подключении к серверу — блокируем (режим моста).
        /// </summary>
        private void UpdateCommandSectionEnabled(bool enabled)
        {
            BuildAndSendButton.IsEnabled = enabled;
            NetworkAddressEntry.IsEnabled = enabled;
            ProtocolPicker.IsEnabled = enabled;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            await _bridge.StartLocalListenerAsync();
        }

        private void SetServerButton_Clicked(object sender, EventArgs e)
        {
            _bridge.SerServerPort(ServerPortEntry.Text);
            _bridge.SetServerAddress(ServerIPAddressEntry.Text);
        }

        private async void ConnectServerButton_Clicked(object sender, EventArgs e)
        {
            await _bridge.ConnectToServerAsync();
        }

        private void DisconnectServerButton_Clicked(object sender, EventArgs e)
        {
            _bridge.DisconnectServer();
        }

        private void ClearLogsButton_Clicked(object sender, EventArgs e)
        {
            HexDataLabel.Text = string.Empty;
        }

        private void ProtocolPicker_SelectedIndexChanged(object sender, EventArgs e)
        {
            _selectedProtocol = ProtocolPicker.SelectedIndex;
        }

        private async void ChangePortButton_Clicked(object sender, EventArgs e)
        {
            if (int.TryParse(ListenPortEntry.Text, out int newPort) && newPort >= 1 && newPort <= 65535)
            {
                await _bridge.ChangeLocalPortAsync(newPort);
            }
            else
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] Некорректный порт. Введите число от 1 до 65535. \n ";
                });
            }
        }

        /// <summary>
        /// Сформировать команду по выбранному протоколу и отправить клиенту.
        /// </summary>
        private async void BuildAndSendButton_Clicked(object sender, EventArgs e)
        {
            if (_bridge.IsServerConnected)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] Ручная отправка невозможна: подключены к серверу (режим моста). \n ";
                });
                return;
            }

            if (!_bridge.IsClientConnected)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] Невозможно отправить: TCP клиент не подключён к порту {_bridge.LocalPort}. \n ";
                });
                return;
            }

            var networkAddress = NetworkAddressEntry?.Text?.Trim();
            if (string.IsNullOrEmpty(networkAddress))
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] Введите сетевой адрес прибора. \n ";
                });
                return;
            }

            byte[]? request = null;

            try
            {
                switch (_selectedProtocol)
                {
                    case 0: // SANEXT/ЭКОНОМ
                        List<byte> sanextAddress = Enumerable.Range(0, networkAddress.Length)
                            .Where(x => x % 2 == 0)
                            .Select(x => Convert.ToByte(networkAddress.Substring(x, Math.Min(2, networkAddress.Length - x)), 16))
                            .ToList();
                        request = SanextRequest.MakeGetRequest(sanextAddress.ToArray(), SanextRequest.GetReadingType.CJTAll);
                        break;

                    case 1: // Меркурий 206/204
                        _mercuryProtocol.SetNetworkAddress(networkAddress);
                        request = _mercuryProtocol.MakePackage(0x21);
                        break;

                    case 2: // ЭКОНОМ ВОДА
                        ushort waterAddr = ushort.Parse(networkAddress);
                        byte[] waterAddrBytes = BitConverter.GetBytes(waterAddr);
                        request = EconomWaterRequest.MakeGetRequest(waterAddrBytes, EconomWaterRequestType.FirmWareVersion);
                        break;

                    default:
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] Выберите протокол. \n ";
                        });
                        return;
                }
            }
            catch (Exception ex)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    HexDataLabel.Text += $"[{DateTime.Now:HH:mm:ss}] Ошибка формирования команды: {ex.Message} \n ";
                });
                return;
            }

            if (request != null && request.Length > 0)
            {
                await _bridge.SendToClientAsync(request);
            }
        }
    }
}