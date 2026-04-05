namespace MatrixMobile.Protocols
{
    public static class RawByteParser
    {
        public static ushort ParseUShortValue(byte[] bytes)
        {
            byte[] valueBytes = bytes;

            if (valueBytes.Length == 2)
            {
                return BitConverter.ToUInt16(valueBytes, 0);
            }
            else throw new ArgumentException("Некорректные байты для парсинга двубайтового целочисленного значения!");
        }

        public static uint ParseUIntValue(byte[] bytes)
        {
            if (bytes.Length == 4)
            {
                uint value = BitConverter.ToUInt32(bytes, 0);
                return value;
            }
            else throw new ArgumentException("Некорректные байты для парсинга четырёхбайтового целочисленного значения!");
        }

        public static uint ParseUintFromBCD(byte[] bytes)
        {
            int multiplier = 0;
            uint result = 0;

            foreach (var bcdByte in bytes)
            {
                result += (uint)(BCDParser.ByteFromBCD(bcdByte) * Math.Pow(10, multiplier));
                multiplier += 2;
            }

            return result;
        }

        public static string ParseStringFromBCD(byte[] bytes)
        {
            return ParseUintFromBCD(bytes).ToString();
        }

        public static DateTime ParseDateTime(byte[] packet)
        {
            DateTime date;
            if (packet.Length == 2)
            {
                date = new DateTime(
                    BCDParser.ByteFromBCD(packet[1]) + 2000,
                    BCDParser.ByteFromBCD(packet[0]),
                    1);
            }
            else if (packet.Length == 3)
            {
                date = new DateTime(
                    BCDParser.ByteFromBCD(packet[2]) + 2000,
                    BCDParser.ByteFromBCD(packet[1]),
                    BCDParser.ByteFromBCD(packet[0]));
            }
            else if (packet.Length == 7)
            {
                date = new DateTime(
                    BCDParser.ByteFromBCD(packet[5]) + 2000,
                    BCDParser.ByteFromBCD(packet[4]),
                    BCDParser.ByteFromBCD(packet[3]),
                    BCDParser.ByteFromBCD(packet[2]),
                    BCDParser.ByteFromBCD(packet[1]),
                    BCDParser.ByteFromBCD(packet[0]));
            }
            else throw new ArgumentException("Некорректные байты для даты");

            return date;
        }

        public static DateTime ParseUnixTime32(byte[] packet)
        {
            if (packet.Length != 4)
                throw new ArgumentException("Нужно ровно 4 байта");

            uint seconds;

            seconds = (uint)(
                (packet[3] << 24) |
                (packet[2] << 16) |
                (packet[1] << 8) |
                packet[0]);

            DateTimeOffset dto = DateTimeOffset.FromUnixTimeSeconds(seconds);
            return dto.UtcDateTime;
        }

        public static bool IsBitSet(byte b, int position)
        {
            if (position < 0 || position > 7) throw new ArgumentException($"{nameof(position)} должен быть в промежутке от 0 до 7 включительно!");
            return (b & (1 << position)) != 0;
        }
    }

    public static class BCDParser
    {
        public static int ByteFromBCD(byte bcdByte)
        {
            return 10 * (bcdByte >> 4) + (bcdByte & 0x0F);
        }
    }
}
