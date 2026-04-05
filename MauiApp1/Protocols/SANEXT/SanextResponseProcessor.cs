using System;
using static MatrixMobile.Protocols.SANEXT.SanextResponseParser;

namespace MatrixMobile.Protocols.SANEXT
{
    public class SanextResponseProcessor
    {
        public Response ProcessResponse(byte[] response, Action<string> log)
        {
            SanextResponseParser responseParser = new SanextResponseParser();
            Response result = responseParser.ParsePacket(response);

            switch (result)
            {
                case CancelResponse cancel:
                    log("Опрос отменён");
                    break;
                case ErrorResponse error:
                    switch (error.ValidationResult)
                    {
                        case ValidationResult.CrcError:
                            log($"контрольная сумма не сошлась");
                            break;
                        case ValidationResult.NoAnswer:
                            log($"нет ответа");
                            break;
                        case ValidationResult.NotDefined:
                            log($"не определено");
                            break;
                    }
                    break;
                case MBusAllResponse mBusAll:
                    log($"M-BUS ответ");
                    break;
                case CJTAllResponse cJTAll:
                    log(cJTAll.Value?.ToString() ?? string.Empty);
                    break;
            }
            return result;
        }
    }
}
