using System.Net;
using System.Net.Sockets;

namespace MatrixMobile
{

    /// <summary>
    /// Класс для двунаправленной передачи данных между:
    ///  - Локальным клиентом (подключается к приложению)
    ///  - Удалённым сервером (приложение само к нему подключается)
    /// 
    /// А также возможностью заново принять клиента и подключиться к серверу после отключения.
    /// </summary>
    public class TcpBridge : IDisposable
    {
        
        private IPAddress? _serverAddress;    // Адрес удалённого сервера
        private int _serverPort;          // Порт удалённого сервера
        private int _localPort;           // Локальный порт для приёма клиента

        private TcpListener? _listener;            // Локальный TCP-слушатель в приложении
        private TcpClient? _localClient;           // Принятый локальный клиент
        private TcpClient? _remoteServer;          // Подключение к удалённому серверу

        private NetworkStream? _localClientStream; // Поток общения с локальным клиентом
        private NetworkStream? _remoteServerStream;// Поток общения с сервером

        private Task? _localReadTask;              
        private Task? _serverReadTask;             

        private CancellationTokenSource? _cts;     // Токен отмены для фоновых операций

        // Таймаут для сервера
        private const int ConnectTimeoutMs = 5000;
        // Количество попыток переподключения к серверу, это для опции EnableAutoReconnect true
        private const int MaxReconnectAttempts = 3;
        private int _currentReconnectAttempts;

        #region Публичные свойства и события

        /// <summary>
        /// Событие вызывается при изменении статуса подключения локального клиента.
        /// Параметр: true = подключён, false = отключён.
        /// </summary>
        public event Action<bool>? ClientConnectionStatusChanged;

        /// <summary>
        /// Событие вызывается при изменении статуса подключения к удалённому серверу.
        /// Параметр: true = подключён, false = отключён.
        /// </summary>
        public event Action<bool>? ServerConnectionStatusChanged;

        /// <summary>
        /// Событие вызывается при появлении новых лог-сообщений.
        /// </summary>
        public event Action<string>? LogReceived;

        /// <summary>
        /// Событие вызывается при получении сырых байтов от локального клиента.
        /// Используется для парсинга протоколов счётчиков.
        /// </summary>
        public event Action<byte[]>? RawBytesFromClient;

        /// <summary>
        /// Текущее состояние подключения локального клиента.
        /// </summary>
        public bool IsClientConnected { get; private set; }

        /// <summary>
        /// Текущее состояние подключения к удалённому серверу.
        /// </summary>
        public bool IsServerConnected { get; private set; }

        /// <summary>
        /// Включать ли повторные попытки подключиться к серверу, если подключение оборвалось.
        /// </summary>
        public bool EnableAutoReconnect { get; set; } = true;

        /// <summary>
        /// Текущий локальный порт слушания.
        /// </summary>
        public int LocalPort => _localPort;

        #endregion

        public TcpBridge(int localPort)
        {
            _localPort = localPort;
        }
        public void SetServerAddress(string address) 
        {
            try
            {
                _serverAddress = IPAddress.Parse(address);
            }
            catch (Exception) 
            {
                Log("Не удалось задать адрес для сервера!");
            }
        }
        public void SerServerPort(string port) 
        {
            try
            {
                _serverPort = int.Parse(port);
            }
            catch 
            {
                Log("Не удалось задать порт для сервера!");
            }
            
        }

        /// <summary>
        /// Отправить байты подключённому локальному клиенту.
        /// </summary>
        public async Task SendToClientAsync(byte[] data)
        {
            if (!IsClientConnected || _localClientStream == null)
            {
                Log("Невозможно отправить: клиент не подключён.");
                return;
            }

            try
            {
                await _localClientStream.WriteAsync(data);
                Log($"[TX → КЛИЕНТ] {BitConverter.ToString(data).Replace("-", " ")}");
            }
            catch (Exception ex)
            {
                Log($"Ошибка при отправке клиенту: {ex.Message}");
            }
        }

        /// <summary>
        /// Сменить локальный порт слушания. Останавливает текущий слушатель и запускает новый.
        /// </summary>
        public async Task ChangeLocalPortAsync(int newPort)
        {
            if (newPort == _localPort && _listener != null)
            {
                Log($"Порт слушания уже {newPort}.");
                return;
            }

            Log($"Смена порта слушания с {_localPort} на {newPort}...");

            // Останавливаем текущий слушатель
            _cts?.Cancel();
            StopLocalListener();

            _localPort = newPort;

            // Сохраняем в Preferences
            Preferences.Set("ListenPort", newPort);

            // Запускаем заново
            await StartLocalListenerAsync();
        }

        /// <summary>
        /// Запустить слушатель на локальном порту и принять одного клиента.
        /// Если клиент уже был — при желании можно сначала вызвать StopLocalListener() для «перезапуска».
        /// </summary>
        public async Task StartLocalListenerAsync()
        {
            if (_cts == null || _cts.IsCancellationRequested)
            {
                _cts = new CancellationTokenSource();
            }
            try
            {
                _listener = new TcpListener(IPAddress.Any, _localPort);
                _listener.Start();
                Log($"Слушаю локальный порт {_localPort}, жду подключения одного клиента...");
            }
            catch (OperationCanceledException)
            {
                Log("StartLocalListenerAsync отменён.");
                return;
            }
            catch (Exception ex)
            {
                Log($"Ошибка при старте слушателя: {ex.Message}");
                return;
            }

            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    // Принимаем одного клиента
                    _localClient = await _listener.AcceptTcpClientAsync(_cts.Token);

                    if (_localClient != null && _localClient.Connected)
                    {
                        IsClientConnected = true;
                        ClientConnectionStatusChanged?.Invoke(true);
                        Log("Локальный клиент подключён.");

                        _localClientStream = _localClient.GetStream();
                        _localReadTask = Task.Run(() => ReadFromLocalClientLoop(_cts.Token));
                        _ = ConnectToServerAsync();
                        await _localReadTask; // Ждем до тех пор, пока клиент не отключится, потом снова начинаем принимать нового клиента
                    }
                }
                catch (OperationCanceledException)
                {
                    Log("StartLocalListenerAsync отменён.");
                }
                catch (Exception ex)
                {
                    Log($"Ошибка при старте слушателя: {ex.Message}");
                    StopLocalListener();
                }
            }
        }

        /// <summary>
        /// Остановить прослушивание локального порта и закрыть клиентское соединение, если оно было.
        /// </summary>
        public void StopLocalListener()
        {
            try
            {
                _listener?.Stop();
                _listener = null;

                if (_localClient != null)
                {
                    if (_localClient.Connected)
                        _localClient.Close();
                    _localClient.Dispose();
                    _localClient = null;
                }

                _localClientStream?.Dispose();
                _localClientStream = null;

                if (IsClientConnected)
                {
                    IsClientConnected = false;
                    ClientConnectionStatusChanged?.Invoke(false);
                }

                Log("Слушатель остановлен, локальный клиент отключен.");
            }
            catch (Exception ex)
            {
                Log($"Ошибка при остановке слушателя: {ex.Message}");
            }
        }

        /// <summary>
        /// Подключиться к удалённому серверу.
        /// Можно вызывать и повторно (например, если сервер был отключён),
        /// предварительно вызвав DisconnectServer().
        /// </summary>
        public async Task ConnectToServerAsync()
        {
            if (_serverAddress is null || _serverPort == default) 
            {
                Log("Попытка подключения к серверу отменена: не введен адрес сервера и порт.");
                return;
            }
            if (IsServerConnected)
            {
                Log("Попытка подключения к серверу отменена: уже есть активное соединение.");
                return;
            }

            if (_cts == null || _cts.IsCancellationRequested)
            {
                _cts = new CancellationTokenSource();
            }

            try
            {
                _remoteServer = new TcpClient();

                // Подключение с таймаутом
                var connectTask = _remoteServer.ConnectAsync(_serverAddress, _serverPort);
                if (await Task.WhenAny(connectTask, Task.Delay(ConnectTimeoutMs)) != connectTask)
                {
                    throw new TimeoutException(
                        $"Превышено время ожидания ({ConnectTimeoutMs} мс) при подключении к {_serverAddress}:{_serverPort}."
                    );
                }

                // Дождались результата (если не таймаут)
                await connectTask;

                IsServerConnected = true;
                ServerConnectionStatusChanged?.Invoke(true);
                Log($"Подключились к серверу {_serverAddress}:{_serverPort}.");

                _currentReconnectAttempts = 0; // сбрасываем счётчик
                _remoteServerStream = _remoteServer.GetStream();

                // Запуск фоновой задачи чтения
                _serverReadTask = Task.Run(() => ReadFromServerLoop(_cts.Token));
            }
            catch (OperationCanceledException)
            {
                Log("ConnectToServerAsync отменён.");
            }
            catch (Exception ex)
            {
                Log($"Ошибка при подключении к серверу: {ex.Message}");
                DisconnectServer();
            }
        }

        /// <summary>
        /// Отключиться от сервера
        /// </summary>
        public void DisconnectServer()
        {
            try
            {
                if (_remoteServer != null)
                {
                    if (_remoteServer.Connected)
                        _remoteServer.Close();
                    _remoteServer.Dispose();
                    _remoteServer = null;
                }

                _remoteServerStream?.Dispose();
                _remoteServerStream = null;

                if (IsServerConnected)
                {
                    IsServerConnected = false;
                    ServerConnectionStatusChanged?.Invoke(false);
                    Log("Отключились от удалённого сервера.");
                }
            }
            catch (Exception ex)
            {
                Log($"Ошибка при отключении от сервера: {ex.Message}");
            }
        }

        /// <summary>
        /// Фоновый цикл чтения данных от локального клиента.
        /// </summary>
        private async Task ReadFromLocalClientLoop(CancellationToken token)
        {
            var buffer = new byte[8192];
            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (_localClientStream == null || _localClient == null || !_localClient.Connected)
                        break;

                    int bytesRead = await _localClientStream.ReadAsync(buffer.AsMemory(0, buffer.Length), token);
                    if (bytesRead == 0)
                    {
                        Log("Клиент отключился");
                        break;
                    }

                    // Копируем полученные байты
                    byte[] receivedBytes = new byte[bytesRead];
                    Array.Copy(buffer, receivedBytes, bytesRead);

                    string hexMessage = BitConverter.ToString(buffer, 0, bytesRead).Replace("-", " ");

                    Log($"[RX ← КЛИЕНТ] {hexMessage}");

                    // Генерируем событие с сырыми байтами для парсинга
                    RawBytesFromClient?.Invoke(receivedBytes);

                    // Пересылаем на сервер, если он подключён
                    if (IsServerConnected && _remoteServerStream != null)
                    {
                        try
                        {
                            await _remoteServerStream.WriteAsync(buffer.AsMemory(0, bytesRead), token);
                            Log("[СООБЩЕНИЕ] Успешно переслано на сервер.");
                        }
                        catch (Exception ex)
                        {
                            Log($"[СООБЩЕНИЕ] Ошибка при пересылке на сервер: {ex.Message}");
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Log($"Чтение от локального клиента отменено {nameof(OperationCanceledException)}.");
            }
            catch (Exception ex)
            {
                Log($"Ошибка в цикле чтения от клиента: {ex.Message}");
            }
            finally
            {
                // Очищаем ресурсы
                if (_localClient != null)
                {
                    if (_localClient.Connected) _localClient.Close();
                    _localClient.Dispose();
                    _localClient = null;
                }

                if (_localClientStream != null)
                {
                    _localClientStream.Dispose();
                    _localClientStream = null;
                }

                if (IsClientConnected)
                {
                    IsClientConnected = false;
                    ClientConnectionStatusChanged?.Invoke(false);
                }

                Log("Локальный клиент отключён, поток чтения от клиента завершён.");
            }
        }

        /// <summary>
        /// Фоновый цикл чтения данных от сервера.
        /// </summary>
        private async Task ReadFromServerLoop(CancellationToken token)
        {
            var buffer = new byte[8192];
            try
            {
                while (!token.IsCancellationRequested)
                {
                    if (_remoteServerStream == null || _remoteServer == null || !_remoteServer.Connected)
                        break;

                    int bytesRead = await _remoteServerStream.ReadAsync(buffer.AsMemory(0, buffer.Length), token);
                    if (bytesRead == 0)
                    {
                        // Сервер корректно закрыл соединение
                        Log("Сервер разорвал соединение (Read=0).");
                        break;
                    }

                    string hexMessage = BitConverter.ToString(buffer, 0, bytesRead).Replace("-", " ");

                    Log($"[RX ← СЕРВЕР] {hexMessage}");

                    // Пересылаем клиенту, если он подключён
                    if (IsClientConnected && _localClientStream != null)
                    {
                        try
                        {
                            await _localClientStream.WriteAsync(buffer.AsMemory(0, bytesRead), token);
                            Log("[СООБЩЕНИЕ] Успешно переслано клиенту.");
                        }
                        catch (Exception ex)
                        {
                            Log($"[СООБЩЕНИЕ] Ошибка при пересылке клиенту: {ex.Message}");
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Log("Чтение от сервера отменено (OperationCanceledException).");
            }
            catch (Exception ex)
            {
                Log($"Ошибка в цикле чтения от сервера: {ex.Message}");
            }
            finally
            {
                // Закрываем соединение
                if (_remoteServer != null)
                {
                    if (_remoteServer.Connected) _remoteServer.Close();
                    _remoteServer.Dispose();
                    _remoteServer = null;
                }

                if (_remoteServerStream != null)
                {
                    _remoteServerStream.Dispose();
                    _remoteServerStream = null;
                }

                if (IsServerConnected)
                {
                    IsServerConnected = false;
                    ServerConnectionStatusChanged?.Invoke(false);
                }

                Log("Сервер отключён, поток чтения от сервера завершён.");

                // Попробуем переподключиться (если включен AutoReconnect)
                if (EnableAutoReconnect && _cts is { IsCancellationRequested: false })
                {
                    if (_currentReconnectAttempts < MaxReconnectAttempts)
                    {
                        _currentReconnectAttempts++;
                        Log($"Пытаемся переподключиться к серверу... (попытка {_currentReconnectAttempts} из {MaxReconnectAttempts})");

                        // Задержка перед повторной попыткой
                        await Task.Delay(2000, _cts.Token);

                        if (!_cts.Token.IsCancellationRequested)
                        {
                            _ = ConnectToServerAsync(); // Запускаем в фоне
                        }
                    }
                    else
                    {
                        Log("Превышено максимальное число попыток переподключения. Авто-подключение остановлено.");
                    }
                }
            }
        }

        /// <summary>
        /// Завершить работу и освободить все ресурсы (и клиента, и сервер).
        /// </summary>
        public void Dispose()
        {
            try
            {
                _cts?.Cancel();  // отменяем все фоновые операции

                StopLocalListener();
                DisconnectServer();

                _cts?.Dispose();
            }
            catch (Exception ex)
            {
                // Ловим любые ошибки в процессе Dispose
                Log($"Ошибка в Dispose: {ex.Message}");
            }
        }

        // Удобный метод для логирования в одном месте
        private void Log(string message)
        {
            LogReceived?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
