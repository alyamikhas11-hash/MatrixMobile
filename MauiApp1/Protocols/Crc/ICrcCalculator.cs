namespace MatrixMobile.Protocols.Crc
{
    public interface ICrcCalculator
    {
        int CrcDataLength { get; }
        CrcResult Calculate(byte[] buffer, int offset, int length);
    }
}
