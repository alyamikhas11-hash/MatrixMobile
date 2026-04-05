namespace MatrixMobile.Protocols
{
    public class DataAnswer<T> : Answer
    {
        public T? Data { get; set; }
        public DataAnswer(T? data)
            : this(DeviceError.NO_ERROR, string.Empty, data)
        {
        }

        public DataAnswer(DeviceError errorCode, string description, T? data = default)
            : base(errorCode, description)
        {
            Data = data;
        }

        public DataAnswer()
        {
        }

        public static DataAnswer<T> Result(DeviceError errorCode, string description, T? data = default)
        {
            return new DataAnswer<T>(errorCode, description, data);
        }
    }

    public class Answer
    {
        public DeviceError ErrorCode { get; set; }
        public bool Success { get; set; }
        public string Description { get; set; } = string.Empty;

        public Answer(DeviceError errorCode, string description)
        {
            ErrorCode = errorCode;
            Success = string.IsNullOrEmpty(description);
            Description = description;
        }

        public Answer()
        {
        }

        public static Answer Ok()
        {
            return new Answer(DeviceError.NO_ERROR, string.Empty);
        }

        public static Answer Result(DeviceError errorCode, string description)
        {
            return new Answer(errorCode, description);
        }
    }

    public enum DeviceError
    {
        NO_ERROR = 0,
        NO_ANSWER,
        TOO_SHORT_ANSWER,
        ANSWER_LENGTH_ERROR,
        ADDRESS_ERROR,
        CRC_ERROR,
        DEVICE_EXCEPTION,
        UNSUPPORTED_PARAMETER
    }
}
