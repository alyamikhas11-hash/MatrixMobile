using MatrixMobile.Protocols.Crc;

namespace MatrixMobile.Protocols.SANEXT
{
    public class SanextResponseParser
    {
        public Response ParsePacket(byte[] answer)
        {
            Response response;

            var validation = ValidateResponse(answer);

            if (validation is ValidationResult.Ok)
            {
                response = ParseResponse(answer);
            }
            else response = new ErrorResponse();

            response.ValidationResult = validation;

            return response;
        }

        private Response ParseResponse(byte[] response)
        {
            byte type1 = response[14];
            byte type2 = response[15];

            if (type1 == 0x1F && type2 == 0x90)
            {
                CJTAllResponse cJT = new CJTAllResponse();

                byte[] networkAddressBytes = response.Skip(5).Take(4).ToArray();
                uint networkAddress = RawByteParser.ParseUintFromBCD(networkAddressBytes);

                byte[] dateBytes = response.Skip(51).Take(7).ToArray();
                DateTime currentDate = RawByteParser.ParseDateTime(dateBytes);

                byte[] waterSupplyTempBytes = response.Skip(42).Take(3).ToArray();
                double WaterSupplyTemp = (RawByteParser.ParseUintFromBCD(waterSupplyTempBytes) * 0.01);

                byte[] BackWaterTempBytes = response.Skip(45).Take(3).ToArray();
                double BackWaterTemp = (RawByteParser.ParseUintFromBCD(BackWaterTempBytes) * 0.01);

                byte[] HeatValueBytes = response.Skip(23).Take(4).ToArray();
                double HeatValue = (RawByteParser.ParseUintFromBCD(HeatValueBytes) * 0.01);

                byte[] VolumeValueBytes = response.Skip(28).Take(4).ToArray();
                double VolumeValue = (RawByteParser.ParseUintFromBCD(VolumeValueBytes) * 0.01);

                byte[] RashodValueBytes = response.Skip(33).Take(4).ToArray();
                double RashodValue = (RawByteParser.ParseUintFromBCD(RashodValueBytes) * 0.01);

                CJTAll cJTAll = new CJTAll
                {
                    NetworkAddress = networkAddress,
                    CurrentDate = currentDate,
                    WaterSupplyTemp = WaterSupplyTemp,
                    BackWaterTemp = BackWaterTemp,
                    ConsumptionCurr = HeatValue,
                    VolumeCurr = VolumeValue,
                    RashodCurr = RashodValue
                };
                cJT.Value = cJTAll;

                return cJT;
            }
            else
            {
                return new ErrorResponse { Value = "Неизвестный тип ответа" };
            }
        }

        public class Response
        {
            public ValidationResult ValidationResult { get; set; }
        }

        public class Response<T> : Response
        {
            public T? Value { get; set; }
        }

        public class CancelResponse : Response<string> { }
        public class ErrorResponse : Response<string> { }
        public class MBusAllResponse : Response<MBusAll> { }
        public class CJTAllResponse : Response<CJTAll>
        {
            public override string? ToString()
            {
                return Value?.ToString();
            }
        }

        public class MBusAll { }

        public class CJTAll
        {
            public uint NetworkAddress { get; set; }
            public DateTime CurrentDate { get; set; }
            public double WaterSupplyTemp { get; set; }
            public double BackWaterTemp { get; set; }
            public double ConsumptionCurr { get; set; }
            public double VolumeCurr { get; set; }
            public double RashodCurr { get; set; }

            public override string ToString()
            {
                return $":Сетевой адрес:{NetworkAddress}\t" +
                    $"Время:{CurrentDate}\t" +
                    $"Тепло:{ConsumptionCurr}гКал\t" +
                    $"Обьем:{VolumeCurr}m3\t" +
                    $"Расход:{RashodCurr}m3/ч\t" +
                    $"Т прям:{WaterSupplyTemp}°C\t" +
                    $"Т обр:  {BackWaterTemp}°C";
            }
        }

        private ValidationResult ValidateResponse(byte[] answer)
        {
            if (answer.Length == 0)
            {
                return ValidationResult.NoAnswer;
            }

            if (answer.Length == 1)
            {
                if (answer[0] == 0xE5)
                {
                    return ValidationResult.Ok;
                }
            }

            if (!CRCMBUS.VerifyCrcMBUS(answer.Skip(3).Take(answer.Length - (2 + 3)).ToArray(), answer[answer.Length - 2]))
            {
                return ValidationResult.CrcError;
            }

            return ValidationResult.Ok;
        }

        public enum ValidationResult
        {
            NotDefined = 0,
            CrcError,
            NoAnswer,
            Ok
        }
    }
}
