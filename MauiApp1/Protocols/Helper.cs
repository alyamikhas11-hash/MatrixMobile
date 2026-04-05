namespace MatrixMobile.Protocols
{
    public class Helper
    {
        public static int ConvertFromBcd(byte bcd)
        {
            return ConvertFromBcd(new byte[] { bcd }, 0, 1);
        }

        public static int ConvertFromBcd(byte[] bcd, int startIndex, int length)
        {
            if (bcd == null || startIndex < 0 || length <= 0 || startIndex >= bcd.Length || startIndex + length > bcd.Length)
                return 0;

            string str = string.Empty;
            for (int i = startIndex; i < startIndex + length; i++)
            {
                str += bcd[i].ToString("X");
            }
            if (int.TryParse(str, out int result))
            {
                return result;
            }
            return 0;
        }

        public static byte ConvertToBcd(int value)
        {
            var valStr = value.ToString();
            return Convert.ToByte(valStr, 16);
        }

        public static double[]? ParseCount4(byte[] data)
        {
            if (data.Length < 16) return null;
            double[] result = new double[4];
            for (int i = 0; i < 4; i++)
            {
                result[i] = ConvertFromBcd(data[i * 4]) * 10000 + ConvertFromBcd(data[i * 4 + 1]) * 100 + ConvertFromBcd(data[i * 4 + 2]) * 1 + ConvertFromBcd(data[i * 4 + 3]) * 0.01;
            }

            return result;
        }
    }
}
