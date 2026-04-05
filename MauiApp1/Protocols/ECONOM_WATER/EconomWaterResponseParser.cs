using System.Text;
using MatrixMobile.Protocols.Crc;

namespace MatrixMobile.Protocols.ECONOM_WATER
{
    public class EconomWaterResponseParser
    {
        public EconomWaterResponse ParsePacket(byte[] answer)
        {
            EconomWaterResponse response;

            var validation = ValidateResponse(answer);

            if (validation is ValidationResult.Ok)
            {
                response = ParseResponse(answer);
            }
            else response = new ErrorResponse();

            response.ValidationResult = validation;

            return response;
        }

        public EconomWaterResponse ParseResponse(byte[] response)
        {
            var parsedResponse = new FirmwareResponse();

            byte[] payload = response.Skip(8).Take(response.Length - 8 - 1).ToArray();
            string ascii = Encoding.ASCII.GetString(payload);
            ushort networkAddressValue = BitConverter.ToUInt16(response.Skip(1).Take(2).ToArray(), 0);

            Firmware firmware = new Firmware()
            {
                FirmwareTextVersion = ascii,
                NetworkAddress = networkAddressValue
            };

            parsedResponse.Value = firmware;

            return parsedResponse;
        }

        private ValidationResult ValidateResponse(byte[] answer)
        {
            if (answer.Length == 0)
            {
                return ValidationResult.NoAnswer;
            }

            if (!CRCMBUS.VerifyCrc8Dallas(answer))
            {
                return ValidationResult.CrcError;
            }

            return ValidationResult.Ok;
        }

        public class EconomWaterResponse
        {
            public ValidationResult ValidationResult { get; set; }
        }

        public class EconomWaterResponse<T> : EconomWaterResponse
        {
            public T? Value { get; set; }
        }

        public enum ValidationResult
        {
            NotDefined = 0,
            CrcError,
            NoAnswer,
            Ok
        }

        public class ErrorResponse : EconomWaterResponse<string> { }

        public class FirmwareResponse : EconomWaterResponse<Firmware> { }

        public class Firmware
        {
            public string FirmwareTextVersion { get; set; } = string.Empty;
            public ushort NetworkAddress { get; set; }

            public override string ToString()
            {
                return $"Сетевой адрес: {NetworkAddress} " +
                       $"Версия прошивки: {FirmwareTextVersion} ";
            }
        }
    }
}
