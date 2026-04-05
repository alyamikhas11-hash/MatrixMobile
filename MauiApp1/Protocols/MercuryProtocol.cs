using MatrixMobile.Protocols.Crc;

namespace MatrixMobile.Protocols
{
    /// <summary>
    /// Логика формирования запросов и парсинга ответов для счётчиков Меркурий 206/204
    /// </summary>
    public class MercuryProtocol
    {
        private uint? _networkAddress;

        public void SetNetworkAddress(string addressText)
        {
            _networkAddress = uint.Parse(addressText);
        }

        /// <summary>
        /// Формирует пакет‐запрос для Меркурий 206/204.
        /// По умолчанию cmd=0x21 => чтение даты/времени.
        /// </summary>
        public byte[] MakePackage(byte cmd = 0x21, byte[]? data = null)
        {
            var result = new List<byte>();

            result.AddRange(GetNaPacket());
            result.Add(cmd);
            if (data != null)
            {
                result.AddRange(data);
            }
            var crc = new Crc16Modbus();
            var crcResult = crc.Calculate(result.ToArray(), 0, result.Count).CrcData;
            if (crcResult != null)
            {
                result.AddRange(crcResult);
            }

            return result.ToArray();
        }

        private byte[] GetNaPacket()
        {
            if (_networkAddress == null)
            {
                return Array.Empty<byte>();
            }
            var result = BitConverter.GetBytes(_networkAddress.Value);
            return result.Reverse().ToArray();
        }

        /// <summary>
        /// Пытается распарсить ответ Меркурий 206/204 (чтение времени).
        /// Возвращает строку с результатом парсинга или сообщением об ошибке.
        /// </summary>
        public string TryParseTimeResponse(byte[] response)
        {
            if (response.Length == 0)
            {
                return "Нет ответа";
            }
            if (response.Length < 6)
            {
                return "В кадре ответа не может содержаться менее 6 байт";
            }

            // Обрезаем лишние байты с конца, пока CRC не сойдётся
            var trimmed = response;
            do
            {
                if (CrcResult.Check(trimmed, new Crc16Modbus())) break;
                trimmed = trimmed.Take(trimmed.Length - 1).ToArray();
            }
            while (trimmed.Length > 6);

            if (!CrcResult.Check(trimmed, new Crc16Modbus()))
            {
                return "Контрольная сумма кадра не сошлась";
            }

            var answer = trimmed.Take(trimmed.Length - 2).Skip(5).ToArray();

            if (answer.Length == 7)
            {
                try
                {
                    var sec = Helper.ConvertFromBcd(answer[3]);
                    var min = Helper.ConvertFromBcd(answer[2]);
                    var hour = Helper.ConvertFromBcd(answer[1]);
                    var day = Helper.ConvertFromBcd(answer[4]);
                    var mon = Helper.ConvertFromBcd(answer[5]);
                    var year = Helper.ConvertFromBcd(answer[6]);

                    return $"Дата и время на приборе: {hour}:{min}:{sec} {day}/{mon}/{year}";
                }
                catch
                {
                    return "Ошибка при парсинге ответа Меркурий";
                }
            }

            return "Неизвестный формат ответа Меркурий";
        }
    }
}
