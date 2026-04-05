namespace MatrixMobile.Protocols.Crc
{
    /// <summary>
    /// Проверка и вычисление CRC для протокола M-BUS. Не путать с MODBUS!
    /// </summary>
    public static class CRCMBUS
    {
        public static bool VerifyCrcMBUS(byte[] request, byte requestCrc)
        {
            byte calculatedCrc = 0;
            foreach (var b in request)
            {
                calculatedCrc += b;
            }
            return calculatedCrc == requestCrc;
        }

        public static byte CalcCrcMBUS(byte[] request)
        {
            byte calculatedCrc = 0;
            foreach (var b in request)
            {
                calculatedCrc += b;
            }
            return calculatedCrc;
        }

        public static byte Crc8Dallas(byte[] data)
        {
            byte crc = 0x00;

            for (int i = 0; i < data.Length; i++)
            {
                crc ^= data[i];

                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 0x01) != 0)
                        crc = (byte)((crc >> 1) ^ 0x8C);
                    else
                        crc >>= 1;
                }
            }

            return crc;
        }

        public static bool VerifyCrc8Dallas(byte[] frame)
        {
            if (frame == null || frame.Length < 2)
                return false;

            int dataLength = frame.Length - 1;
            byte expectedCrc = frame[frame.Length - 1];

            byte crc = 0x00;
            for (int i = 0; i < dataLength; i++)
            {
                crc ^= frame[i];

                for (int bit = 0; bit < 8; bit++)
                {
                    if ((crc & 0x01) != 0)
                        crc = (byte)((crc >> 1) ^ 0x8C);
                    else
                        crc >>= 1;
                }
            }

            return crc == expectedCrc;
        }
    }
}
