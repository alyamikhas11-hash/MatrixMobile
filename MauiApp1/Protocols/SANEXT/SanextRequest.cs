using MatrixMobile.Protocols.Crc;

namespace MatrixMobile.Protocols.SANEXT
{
    public static class SanextRequest
    {
        public static byte[] MakeGetRequest(byte[] networkAddress, GetReadingType type)
        {
            var request = new List<byte>();

            switch (type)
            {
                case GetReadingType.CJTAll:
                    request.AddRange([0xFE, 0xFE, 0x68, 0x20]);
                    request.AddRange(networkAddress.Reverse());
                    request.AddRange([0x01, 0x74, 0x00]);
                    request.AddRange([0x01, 0x03, 0x1F, 0x90, 0x00]);
                    request.Add(CRCMBUS.CalcCrcMBUS(request.Skip(2).ToArray()));
                    request.Add(0x16);
                    break;
                default: throw new ArgumentException($"Неподдерживаемый {nameof(GetReadingType)} {type}");
            }

            return request.ToArray();
        }

        public enum GetReadingType
        {
            MBusSelect,
            MBusAll,
            CJTAll
        }
    }
}
