using MatrixMobile.Protocols.Crc;

namespace MatrixMobile.Protocols.ECONOM_WATER
{
    public class EconomWaterRequest
    {
        public static byte[] MakeGetRequest(byte[] networkAddress, EconomWaterRequestType type)
        {
            var request = new List<byte>();

            switch (type)
            {
                case EconomWaterRequestType.FirmWareVersion:
                    if (networkAddress.Length == 0 || networkAddress.Length > 4) throw new ArgumentException($"Неправильный {nameof(networkAddress)}");
                    byte[] reversedAddress = new byte[networkAddress.Length];
                    Array.Copy(networkAddress, reversedAddress, reversedAddress.Length);

                    request.Add(0x02);
                    request.AddRange(reversedAddress);

                    List<byte> payloadContent = new List<byte>
                    {
                        0x01,
                        0x0A
                    };

                    short payloadCount = (short)payloadContent.Count;
                    byte[] payloadCountbytes = BitConverter.GetBytes((short)payloadCount);

                    request.AddRange(payloadCountbytes);
                    request.AddRange(payloadContent);
                    request.Add(CRCMBUS.Crc8Dallas(request.ToArray()));
                    break;
                default: throw new ArgumentException($"Неподдерживаемый {nameof(EconomWaterRequestType)} {type}");
            }

            return request.ToArray();
        }
    }

    public enum EconomWaterRequestType
    {
        FirmWareVersion
    }
}
