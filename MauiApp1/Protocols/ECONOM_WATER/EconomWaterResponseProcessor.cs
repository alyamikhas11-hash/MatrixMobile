using System;
using static MatrixMobile.Protocols.ECONOM_WATER.EconomWaterResponseParser;

namespace MatrixMobile.Protocols.ECONOM_WATER
{
    public class EconomWaterResponseProcessor
    {
        public EconomWaterResponse ProcessResponse(byte[] response, Action<string> log)
        {
            EconomWaterResponseParser responseParser = new EconomWaterResponseParser();
            EconomWaterResponse result = responseParser.ParsePacket(response);

            switch (result)
            {
                case FirmwareResponse firmware:
                    log(firmware.Value?.ToString() ?? string.Empty);
                    break;
                case ErrorResponse error:
                    switch (error.ValidationResult)
                    {
                        case ValidationResult.CrcError:
                            log("Ошибка CRC ответа ЭКОНОМ ВОДА");
                            break;
                        case ValidationResult.NoAnswer:
                            log("Нет ответа от ЭКОНОМ ВОДА");
                            break;
                    }
                    break;
            }

            return result;
        }
    }
}
