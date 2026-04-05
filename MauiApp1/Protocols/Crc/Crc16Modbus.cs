namespace MatrixMobile.Protocols.Crc
{
    public class Crc16Modbus : ICrcCalculator
    {
        private ushort[] _table;
        private bool _isBackward;

        public int CrcDataLength { get { return 2; } }

        public Crc16Modbus(bool isBackward)
        {
            this._isBackward = isBackward;

            ushort polynomial = 0xA001;
            _table = new ushort[256];
            ushort value;
            ushort temp;

            for (ushort i = 0; i < _table.Length; i++)
            {
                value = 0;
                temp = i;
                for (byte j = 0; j < 8; j++)
                {
                    if (((value ^ temp) & 0x0001) != 0)
                    {
                        value = (ushort)((value >> 1) ^ polynomial);
                    }
                    else
                    {
                        value >>= 1;
                    }
                    temp >>= 1;
                }
                _table[i] = value;
            }
        }

        public Crc16Modbus() : this(false) { }

        public CrcResult Calculate(byte[] buffer, int offset, int length)
        {
            ushort crc = 0xFFFF;

            if (_isBackward)
            {
                for (int i = length - 1; i >= offset; i--)
                {
                    byte index = (byte)(crc ^ buffer[i]);
                    crc = (ushort)((crc >> 8) ^ _table[index]);
                }
            }
            else
            {
                for (int i = offset; i < length; i++)
                {
                    byte index = (byte)(crc ^ buffer[i]);
                    crc = (ushort)((crc >> 8) ^ _table[index]);
                }
            }

            CrcResult crc16 = new CrcResult(new byte[] { (byte)(crc & 0x00ff), (byte)(crc >> 8) });

            return crc16;
        }
    }
}
