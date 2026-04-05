namespace MatrixMobile.Protocols.Crc
{
    public class CrcResult
    {
        public byte[]? CrcData { get; private set; }

        public CrcResult(byte[]? crcData)
        {
            CrcData = crcData;
        }

        public static CrcResult Calc(byte[] buffer, int offset, int length, ICrcCalculator calculator)
        {
            if (calculator != null && buffer.Length > offset && buffer.Length - offset >= length)
            {
                return calculator.Calculate(buffer, offset, length);
            }
            return new CrcResult(null);
        }

        public static CrcResult Calc(byte[] buffer, ICrcCalculator calculator)
        {
            return Calc(buffer, 0, buffer.Length, calculator);
        }

        public static bool Check(byte[] buffer, int offset, int length, ICrcCalculator calculator)
        {
            bool success = false;

            if (calculator != null &&
                buffer.Length > offset &&
                buffer.Length - offset >= length &&
                length > calculator.CrcDataLength)
            {
                var crc = Calc(buffer, offset, length - calculator.CrcDataLength, calculator);
                if (crc.CrcData != null)
                {
                    success = crc.CrcData.Length == calculator.CrcDataLength;
                    for (int i = 0; i < calculator.CrcDataLength; i++)
                    {
                        if (!success) break;
                        success &= buffer[offset + length - calculator.CrcDataLength + i] == crc.CrcData[i];
                    }
                }
            }

            return success;
        }

        public static bool CheckReverse(byte[] buffer, int offset, int length, ICrcCalculator calculator)
        {
            bool success = false;

            if (calculator != null &&
                buffer.Length > offset &&
                buffer.Length - offset >= length &&
                length > calculator.CrcDataLength)
            {
                var crc = Calc(buffer, offset, length - calculator.CrcDataLength, calculator);
                if (crc.CrcData != null)
                {
                    success = crc.CrcData.Length == calculator.CrcDataLength;
                    var reversedCrc = crc.CrcData.Reverse().ToArray();
                    for (int i = 0; i < calculator.CrcDataLength; i++)
                    {
                        if (!success) break;
                        success &= buffer[offset + length - calculator.CrcDataLength + i] == reversedCrc[i];
                    }
                }
            }

            return success;
        }

        public static bool Check(byte[] buffer, ICrcCalculator calculator)
        {
            return Check(buffer, 0, buffer.Length, calculator);
        }

        public static bool CheckReverse(byte[] buffer, ICrcCalculator calculator)
        {
            return CheckReverse(buffer, 0, buffer.Length, calculator);
        }
    }
}
